using System.Globalization;
using System.Text.Json;
using CryptoTaxBR.Application.Abstractions.Blockchain;

namespace CryptoTaxBR.Infrastructure.Blockchain;

public sealed record HeliusPage(
    IReadOnlyList<ExplorerRawTransaction> Transactions,
    string? LastSignature,
    int SourceTransactionCount,
    string? ErrorMessage)
{
    public static HeliusPage Empty() => new([], null, 0, null);

    public static HeliusPage Failed(string message) => new([], null, 0, message);
}

/// <summary>
/// Maps Helius Enhanced Transactions address history into flat explorer rows (native + SPL transfers).
/// Amounts stay in base units (lamports / raw token amount). See Helius docs for field shapes.
/// </summary>
public static class HeliusResponseReader
{
    private const int SolDecimals = 9;
    private const int FeeEventIndex = -1;

    public static HeliusPage Read(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind == JsonValueKind.Object)
        {
            if (root.TryGetProperty("error", out var error))
            {
                return HeliusPage.Failed(error.GetString() ?? "Helius recusou a consulta.");
            }

            return HeliusPage.Failed("Resposta do Helius em formato inesperado.");
        }

        if (root.ValueKind != JsonValueKind.Array)
        {
            return HeliusPage.Failed("Resposta do Helius em formato inesperado.");
        }

        var transactions = new List<ExplorerRawTransaction>();
        string? lastSignature = null;
        var sourceCount = root.GetArrayLength();
        foreach (var tx in root.EnumerateArray())
        {
            transactions.AddRange(MapTransaction(tx));
            if (tx.TryGetProperty("signature", out var signatureElement)
                && signatureElement.ValueKind == JsonValueKind.String)
            {
                lastSignature = signatureElement.GetString();
            }
        }

        return new HeliusPage(transactions, lastSignature, sourceCount, null);
    }

    private static IEnumerable<ExplorerRawTransaction> MapTransaction(JsonElement tx)
    {
        var signature = RequiredString(tx, "signature");
        var slot = RequiredInt64(tx, "slot");
        var occurredAt = RequiredTimestamp(tx, "timestamp");
        var fee = ReadInt64(tx, "fee");
        var feePayer = OptionalString(tx, "feePayer");
        var rawJson = tx.GetRawText();
        var succeeded = ReadSucceeded(tx);
        var decimalsByMint = ReadDecimalsByMint(tx);

        var nativeTransfers = tx.TryGetProperty("nativeTransfers", out var natives)
            && natives.ValueKind == JsonValueKind.Array
            ? natives
            : default;
        var tokenTransfers = tx.TryGetProperty("tokenTransfers", out var tokens)
            && tokens.ValueKind == JsonValueKind.Array
            ? tokens
            : default;

        var index = 0;

        if (nativeTransfers.ValueKind == JsonValueKind.Array)
        {
            foreach (var transfer in natives.EnumerateArray())
            {
                var from = RequiredString(transfer, "fromUserAccount");
                var to = OptionalString(transfer, "toUserAccount");
                var amount = ReadInt64(transfer, "amount");
                yield return new ExplorerRawTransaction(
                    signature,
                    slot,
                    occurredAt,
                    from,
                    to,
                    ExplorerMovementKind.Native,
                    NativeAssetIdentifier: "sol",
                    AssetSymbol: "SOL",
                    AssetName: "Solana",
                    amount?.ToString(CultureInfo.InvariantCulture),
                    ValueDecimals: SolDecimals,
                    FeeRaw: null,
                    FeeDecimals: null,
                    TokenContract: null,
                    EventIndex: index,
                    succeeded,
                    rawJson);
                index++;
            }
        }

        if (tokenTransfers.ValueKind == JsonValueKind.Array)
        {
            foreach (var transfer in tokens.EnumerateArray())
            {
                var from = RequiredString(transfer, "fromUserAccount");
                var to = OptionalString(transfer, "toUserAccount");
                var mint = RequiredString(transfer, "mint");
                var amount = ReadTokenAmount(transfer, decimalsByMint, mint);
                decimalsByMint.TryGetValue(mint, out var decimals);
                yield return new ExplorerRawTransaction(
                    signature,
                    slot,
                    occurredAt,
                    from,
                    to,
                    ExplorerMovementKind.Token,
                    NativeAssetIdentifier: null,
                    AssetSymbol: mint,
                    AssetName: mint,
                    amount,
                    decimals,
                    FeeRaw: null,
                    FeeDecimals: null,
                    TokenContract: mint,
                    EventIndex: 1000 + index,
                    succeeded,
                    rawJson);
                index++;
            }
        }

        if (fee is > 0 && !string.IsNullOrWhiteSpace(feePayer))
        {
            yield return new ExplorerRawTransaction(
                signature,
                slot,
                occurredAt,
                feePayer.Trim(),
                To: null,
                ExplorerMovementKind.Native,
                NativeAssetIdentifier: "sol",
                AssetSymbol: "SOL",
                AssetName: "Solana",
                ValueRaw: "0",
                ValueDecimals: SolDecimals,
                fee.Value.ToString(CultureInfo.InvariantCulture),
                FeeDecimals: SolDecimals,
                TokenContract: null,
                EventIndex: FeeEventIndex,
                succeeded,
                rawJson);
        }
    }

    private static Dictionary<string, int> ReadDecimalsByMint(JsonElement tx)
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        if (!tx.TryGetProperty("accountData", out var accounts) || accounts.ValueKind != JsonValueKind.Array)
        {
            return map;
        }

        foreach (var account in accounts.EnumerateArray())
        {
            if (!account.TryGetProperty("tokenBalanceChanges", out var changes)
                || changes.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var change in changes.EnumerateArray())
            {
                var mint = OptionalString(change, "mint");
                if (string.IsNullOrWhiteSpace(mint))
                {
                    continue;
                }

                if (!change.TryGetProperty("rawTokenAmount", out var raw)
                    || !raw.TryGetProperty("decimals", out var decimalsElement))
                {
                    continue;
                }

                if (decimalsElement.TryGetInt32(out var decimals) && decimals >= 0)
                {
                    map[mint] = decimals;
                }
            }
        }

        return map;
    }

    private static string? ReadTokenAmount(JsonElement transfer, IReadOnlyDictionary<string, int> decimalsByMint, string mint)
    {
        if (transfer.TryGetProperty("tokenAmount", out var amountElement))
        {
            var direct = ReadJsonInt64(amountElement);
            if (direct is not null)
            {
                return direct.Value.ToString(CultureInfo.InvariantCulture);
            }
        }

        return null;
    }

    private static bool? ReadSucceeded(JsonElement tx)
    {
        if (!tx.TryGetProperty("transactionError", out var error))
        {
            return true;
        }

        return error.ValueKind switch
        {
            JsonValueKind.Null => true,
            JsonValueKind.String when string.IsNullOrWhiteSpace(error.GetString()) => true,
            _ => false,
        };
    }

    private static string RequiredString(JsonElement item, string name)
    {
        var value = OptionalString(item, name);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                $"Transação do Helius sem o campo {name}.");
        }

        return value.Trim();
    }

    private static long RequiredInt64(JsonElement item, string name)
    {
        var value = ReadInt64(item, name);
        if (value is null or < 0)
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                $"Transação do Helius com {name} inválido.");
        }

        return value.Value;
    }

    private static DateTimeOffset RequiredTimestamp(JsonElement item, string name)
    {
        var seconds = RequiredInt64(item, name);
        try
        {
            return DateTimeOffset.FromUnixTimeSeconds(seconds);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                "Transação do Helius com data inválida.");
        }
    }

    private static long? ReadInt64(JsonElement item, string name)
    {
        if (!item.TryGetProperty(name, out var property))
        {
            return null;
        }

        return ReadJsonInt64(property);
    }

    private static long? ReadJsonInt64(JsonElement property) =>
        property.ValueKind switch
        {
            JsonValueKind.Number when property.TryGetInt64(out var number) => number,
            JsonValueKind.String when long.TryParse(
                property.GetString(),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var parsed) => parsed,
            _ => null,
        };

    private static string? OptionalString(JsonElement item, string name)
    {
        if (!item.TryGetProperty(name, out var property))
        {
            return null;
        }

        return property.ValueKind == JsonValueKind.String ? property.GetString() : null;
    }
}