using System.Globalization;
using System.Numerics;
using System.Text.Json;
using CryptoTaxBR.Application.Abstractions.Blockchain;

namespace CryptoTaxBR.Infrastructure.Blockchain;

public sealed record NearBlocksPage(
    IReadOnlyList<ExplorerRawTransaction> Transactions,
    string? NextCursor,
    int SourceItemCount,
    string? ErrorMessage)
{
    public static NearBlocksPage Empty() => new([], null, 0, null);

    public static NearBlocksPage Failed(string message) => new([], null, 0, message);
}

/// <summary>
/// Maps NearBlocks account APIs into flat explorer rows (native TRANSFER + FT TRANSFER).
/// Amounts stay in yoctoNEAR / raw token units until normalization.
/// </summary>
public static class NearBlocksResponseReader
{
    private const int NearDecimals = 24;

    public static NearBlocksPage ReadNativeTransactions(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return NearBlocksPage.Failed("Resposta do NearBlocks em formato inesperado.");
            }

            if (root.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
            {
                return NearBlocksPage.Failed(message.GetString() ?? "NearBlocks recusou a consulta.");
            }

            if (!root.TryGetProperty("txns", out var txns) || txns.ValueKind != JsonValueKind.Array)
            {
                return NearBlocksPage.Failed("Resposta do NearBlocks sem lista de transações.");
            }

            var transactions = new List<ExplorerRawTransaction>();
            foreach (var tx in txns.EnumerateArray())
            {
                if (!HasTransferAction(tx))
                {
                    continue;
                }

                if (!TryReadYoctoAmount(tx, "actions_agg", "deposit", out var deposit) || deposit == "0")
                {
                    continue;
                }

                var mapped = MapNativeTransaction(tx, deposit);
                if (mapped is not null)
                {
                    transactions.Add(mapped);
                }
            }

            var next = root.TryGetProperty("cursor", out var cursorElement)
                && cursorElement.ValueKind == JsonValueKind.String
                ? cursorElement.GetString()
                : null;
            return new NearBlocksPage(transactions, next, txns.GetArrayLength(), null);
        }
        catch (JsonException)
        {
            return NearBlocksPage.Failed("Resposta do NearBlocks não pôde ser lida.");
        }
    }

    public static NearBlocksPage ReadFtTransactions(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return NearBlocksPage.Failed("Resposta do NearBlocks em formato inesperado.");
            }

            if (root.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
            {
                return NearBlocksPage.Failed(message.GetString() ?? "NearBlocks recusou a consulta.");
            }

            if (!root.TryGetProperty("txns", out var txns) || txns.ValueKind != JsonValueKind.Array)
            {
                return NearBlocksPage.Failed("Resposta do NearBlocks sem lista de transferências FT.");
            }

            var transactions = new List<ExplorerRawTransaction>();
            foreach (var row in txns.EnumerateArray())
            {
                var cause = OptionalString(row, "cause");
                if (!string.Equals(cause, "TRANSFER", StringComparison.Ordinal))
                {
                    continue;
                }

                var mapped = MapFtTransaction(row);
                if (mapped is not null)
                {
                    transactions.Add(mapped);
                }
            }

            var next = root.TryGetProperty("cursor", out var cursorElement)
                && cursorElement.ValueKind == JsonValueKind.String
                ? cursorElement.GetString()
                : null;
            return new NearBlocksPage(transactions, next, txns.GetArrayLength(), null);
        }
        catch (JsonException)
        {
            return NearBlocksPage.Failed("Resposta do NearBlocks não pôde ser lida.");
        }
    }

    private static bool HasTransferAction(JsonElement tx)
    {
        if (!tx.TryGetProperty("actions", out var actions) || actions.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (var action in actions.EnumerateArray())
        {
            if (!action.TryGetProperty("action", out var kind) || kind.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            if (string.Equals(kind.GetString(), "TRANSFER", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static ExplorerRawTransaction? MapNativeTransaction(JsonElement tx, string depositYocto)
    {
        var hash = RequiredString(tx, "transaction_hash");
        var block = RequiredInt64(tx, "block", "block_height");
        var occurredAt = RequiredNearTimestamp(tx, "block_timestamp");
        var from = RequiredString(tx, "signer_account_id");
        var to = OptionalString(tx, "receiver_account_id");
        var succeeded = ReadSucceeded(tx);
        var feeRaw = TryReadYoctoAmount(tx, "outcomes_agg", "transaction_fee", out var fee) ? fee : null;
        var rawJson = tx.GetRawText();

        return new ExplorerRawTransaction(
            hash,
            block,
            occurredAt,
            from,
            to,
            ExplorerMovementKind.Native,
            NativeAssetIdentifier: "near",
            AssetSymbol: "NEAR",
            AssetName: "NEAR",
            ValueRaw: depositYocto,
            ValueDecimals: NearDecimals,
            FeeRaw: feeRaw,
            FeeDecimals: feeRaw is null ? null : NearDecimals,
            TokenContract: null,
            EventIndex: null,
            Succeeded: succeeded,
            RawJson: rawJson);
    }

    private static ExplorerRawTransaction? MapFtTransaction(JsonElement row)
    {
        if (!row.TryGetProperty("ft", out var ft) || ft.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!TryReadSignedIntegerString(row, "delta_amount", out var delta) || delta == 0)
        {
            return null;
        }

        var affected = RequiredString(row, "affected_account_id");
        var involved = OptionalString(row, "involved_account_id");
        string from;
        string? to;
        var magnitude = delta > 0 ? delta.ToString(CultureInfo.InvariantCulture) : (-delta).ToString(CultureInfo.InvariantCulture);
        if (delta > 0)
        {
            from = involved ?? string.Empty;
            to = affected;
        }
        else
        {
            from = affected;
            to = involved;
        }

        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
        {
            return null;
        }

        var hash = RequiredString(row, "transaction_hash");
        var block = RequiredInt64(row, "block", "block_height");
        var occurredAt = RequiredNearTimestamp(row, "block_timestamp");
        var contract = RequiredString(ft, "contract");
        var symbol = OptionalString(ft, "symbol") ?? contract;
        var name = OptionalString(ft, "name") ?? symbol;
        int? decimals = null;
        if (ft.TryGetProperty("decimals", out var decimalsElement) && decimalsElement.TryGetInt32(out var d))
        {
            decimals = d;
        }
        int? eventIndex = null;
        if (OptionalString(row, "event_index") is { } eventId)
        {
            eventIndex = StableEventIndex(eventId);
        }
        var rawJson = row.GetRawText();

        return new ExplorerRawTransaction(
            hash,
            block,
            occurredAt,
            from,
            to,
            ExplorerMovementKind.Token,
            NativeAssetIdentifier: null,
            AssetSymbol: symbol,
            AssetName: name,
            ValueRaw: magnitude,
            ValueDecimals: decimals,
            FeeRaw: null,
            FeeDecimals: null,
            TokenContract: contract,
            EventIndex: eventIndex,
            Succeeded: true,
            RawJson: rawJson);
    }

    private static int StableEventIndex(string eventId) =>
        Math.Abs(eventId.GetHashCode(StringComparison.Ordinal));

    private static bool? ReadSucceeded(JsonElement tx)
    {
        if (!tx.TryGetProperty("outcomes", out var outcomes) || outcomes.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!outcomes.TryGetProperty("status", out var status))
        {
            return null;
        }

        return status.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            _ => null,
        };
    }

    private static bool TryReadYoctoAmount(
        JsonElement parent,
        string objectProperty,
        string amountProperty,
        out string amount)
    {
        amount = "0";
        if (!parent.TryGetProperty(objectProperty, out var container) || container.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (!container.TryGetProperty(amountProperty, out var value))
        {
            return false;
        }

        if (!TryFormatIntegerToken(value, out amount))
        {
            return false;
        }

        return true;
    }

    private static bool TryReadSignedIntegerString(JsonElement parent, string property, out long value)
    {
        value = 0;
        if (!parent.TryGetProperty(property, out var element))
        {
            return false;
        }

        if (element.ValueKind == JsonValueKind.String
            && long.TryParse(element.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        if (TryFormatIntegerToken(element, out var text)
            && long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        return false;
    }

    private static bool TryFormatIntegerToken(JsonElement value, out string text)
    {
        text = "0";
        switch (value.ValueKind)
        {
            case JsonValueKind.String:
                var s = value.GetString();
                if (string.IsNullOrWhiteSpace(s))
                {
                    return false;
                }

                if (s.Contains('e', StringComparison.OrdinalIgnoreCase)
                    && decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var scientific))
                {
                    text = decimal.Truncate(scientific).ToString("0", CultureInfo.InvariantCulture);
                    return true;
                }

                if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                {
                    text = s.Trim();
                    return true;
                }

                return false;
            case JsonValueKind.Number:
                if (BigInteger.TryParse(
                        value.GetRawText(),
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out var integer))
                {
                    text = integer.ToString(CultureInfo.InvariantCulture);
                    return true;
                }

                if (decimal.TryParse(
                        value.GetRawText(),
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out var decimalValue))
                {
                    text = BigInteger.Parse(
                            decimal.Truncate(decimalValue).ToString("0", CultureInfo.InvariantCulture))
                        .ToString(CultureInfo.InvariantCulture);
                    return true;
                }

                return false;
            default:
                return false;
        }
    }

    private static string RequiredString(JsonElement parent, string property)
    {
        if (!parent.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.String)
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                $"Transação do NearBlocks sem o campo {property}.");
        }

        var text = value.GetString();
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                $"Transação do NearBlocks com {property} inválido.");
        }

        return text;
    }

    private static string? OptionalString(JsonElement parent, string property)
    {
        if (!parent.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = value.GetString();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static long RequiredInt64(JsonElement parent, string objectProperty, string property)
    {
        if (!parent.TryGetProperty(objectProperty, out var container) || container.ValueKind != JsonValueKind.Object)
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                $"Transação do NearBlocks sem o campo {objectProperty}.");
        }

        if (!container.TryGetProperty(property, out var value))
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                $"Transação do NearBlocks sem o campo {property}.");
        }

        if (value.TryGetInt64(out var number))
        {
            return number;
        }

        if (value.ValueKind == JsonValueKind.String
            && long.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
        {
            return number;
        }

        throw new BlockchainExplorerException(
            "ExplorerResponseInvalid",
            $"Transação do NearBlocks com {property} inválido.");
    }

    private static DateTimeOffset RequiredNearTimestamp(JsonElement parent, string property)
    {
        if (!parent.TryGetProperty(property, out var value))
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                $"Transação do NearBlocks sem o campo {property}.");
        }

        if (value.ValueKind == JsonValueKind.String
            && long.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var nanos))
        {
            var seconds = nanos / 1_000_000_000L;
            var sub = nanos % 1_000_000_000L;
            return DateTimeOffset.FromUnixTimeSeconds(seconds).AddTicks(sub / 100);
        }

        if (value.TryGetInt64(out nanos))
        {
            var seconds = nanos / 1_000_000_000L;
            var sub = nanos % 1_000_000_000L;
            return DateTimeOffset.FromUnixTimeSeconds(seconds).AddTicks(sub / 100);
        }

        throw new BlockchainExplorerException(
            "ExplorerResponseInvalid",
            "Transação do NearBlocks com data inválida.");
    }
}