using System.Globalization;
using System.Text.Json;
using CryptoTaxBR.Application.Abstractions.Blockchain;

namespace CryptoTaxBR.Infrastructure.Blockchain;

public sealed record BlockstreamPage(
    IReadOnlyList<ExplorerRawTransaction> Transactions,
    string? OldestTxid,
    string? NewestTxid,
    int SourceTransactionCount,
    string? ErrorMessage)
{
    public static BlockstreamPage Empty() => new([], null, null, 0, null);

    public static BlockstreamPage Failed(string message) => new([], null, null, 0, message);
}

/// <summary>
/// Maps Esplora address transaction pages into flat native BTC rows (per input/output touching the watched address).
/// Amounts stay in satoshis (8 decimals).
/// </summary>
public static class BlockstreamResponseReader
{
    private const int BtcDecimals = 8;
    private const int FeeEventIndex = -1;

    public static BlockstreamPage Read(string json, string watchedAddress)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind == JsonValueKind.Object)
        {
            if (root.TryGetProperty("message", out var message))
            {
                return BlockstreamPage.Failed(message.GetString() ?? "Explorer recusou a consulta.");
            }

            return BlockstreamPage.Failed("Resposta do explorer em formato inesperado.");
        }

        if (root.ValueKind != JsonValueKind.Array)
        {
            return BlockstreamPage.Failed("Resposta do explorer em formato inesperado.");
        }

        var watched = watchedAddress.Trim();
        var transactions = new List<ExplorerRawTransaction>();
        string? oldest = null;
        string? newest = null;
        var sourceCount = root.GetArrayLength();
        foreach (var tx in root.EnumerateArray())
        {
            if (!tx.TryGetProperty("txid", out var txidElement) || txidElement.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            var txid = txidElement.GetString()!;
            newest ??= txid;
            oldest = txid;
            transactions.AddRange(MapTransaction(tx, watched));
        }

        return new BlockstreamPage(transactions, oldest, newest, sourceCount, null);
    }

    private static IEnumerable<ExplorerRawTransaction> MapTransaction(JsonElement tx, string watched)
    {
        var txid = RequiredString(tx, "txid");
        var blockNumber = ReadBlockHeight(tx);
        var occurredAt = ReadTimestamp(tx);
        var rawJson = tx.GetRawText();
        var succeeded = ReadSucceeded(tx);
        var feeSat = ReadTxFeeSat(tx, watched);

        var eventIndex = 0;

        if (tx.TryGetProperty("vin", out var vin) && vin.ValueKind == JsonValueKind.Array)
        {
            foreach (var input in vin.EnumerateArray())
            {
                if (!input.TryGetProperty("prevout", out var prevout) || prevout.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var from = OptionalString(prevout, "scriptpubkey_address");
                if (string.IsNullOrWhiteSpace(from) || !AddressEquals(from, watched))
                {
                    continue;
                }

                var value = ReadSatoshi(prevout, "value");
                var to = ResolveOutgoingRecipient(tx, watched);
                yield return NativeRow(
                    txid,
                    blockNumber,
                    occurredAt,
                    from,
                    to,
                    value,
                    eventIndex,
                    succeeded,
                    rawJson);
                eventIndex++;
            }
        }

        if (tx.TryGetProperty("vout", out var vout) && vout.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var output in vout.EnumerateArray())
            {
                var to = OptionalString(output, "scriptpubkey_address");
                if (string.IsNullOrWhiteSpace(to) || !AddressEquals(to, watched))
                {
                    index++;
                    continue;
                }

                var value = ReadSatoshi(output, "value");
                var from = ResolveIncomingSender(tx, watched);
                yield return NativeRow(
                    txid,
                    blockNumber,
                    occurredAt,
                    from ?? string.Empty,
                    to,
                    value,
                    eventIndex + index,
                    succeeded,
                    rawJson);
                index++;
            }
        }

        if (feeSat > 0)
        {
            yield return new ExplorerRawTransaction(
                txid,
                blockNumber,
                occurredAt,
                watched,
                To: null,
                ExplorerMovementKind.Native,
                NativeAssetIdentifier: "btc",
                AssetSymbol: "BTC",
                AssetName: "Bitcoin",
                ValueRaw: "0",
                ValueDecimals: BtcDecimals,
                FeeRaw: feeSat.ToString(CultureInfo.InvariantCulture),
                FeeDecimals: BtcDecimals,
                TokenContract: null,
                EventIndex: FeeEventIndex,
                succeeded,
                rawJson);
        }
    }

    private static ExplorerRawTransaction NativeRow(
        string txid,
        long blockNumber,
        DateTimeOffset occurredAt,
        string from,
        string? to,
        long? valueSat,
        int eventIndex,
        bool? succeeded,
        string rawJson) =>
        new(
            txid,
            blockNumber,
            occurredAt,
            from,
            to,
            ExplorerMovementKind.Native,
            NativeAssetIdentifier: "btc",
            AssetSymbol: "BTC",
            AssetName: "Bitcoin",
            valueSat?.ToString(CultureInfo.InvariantCulture),
            ValueDecimals: BtcDecimals,
            FeeRaw: null,
            FeeDecimals: null,
            TokenContract: null,
            EventIndex: eventIndex,
            succeeded,
            rawJson);

    private static long ReadTxFeeSat(JsonElement tx, string watched)
    {
        if (!WatchedPaysFee(tx, watched))
        {
            return 0;
        }

        if (tx.TryGetProperty("fee", out var feeElement) && feeElement.TryGetInt64(out var fee))
        {
            return fee > 0 ? fee : 0;
        }

        var inputSum = SumVinFromWatched(tx, watched);
        var outputSum = SumAllVout(tx);
        if (inputSum is null || outputSum is null)
        {
            return 0;
        }

        var implied = inputSum.Value - outputSum.Value;
        return implied > 0 ? implied : 0;
    }

    private static bool WatchedPaysFee(JsonElement tx, string watched)
    {
        if (!tx.TryGetProperty("vin", out var vin) || vin.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (var input in vin.EnumerateArray())
        {
            if (!input.TryGetProperty("prevout", out var prevout))
            {
                continue;
            }

            var from = OptionalString(prevout, "scriptpubkey_address");
            if (from is not null && AddressEquals(from, watched))
            {
                return true;
            }
        }

        return false;
    }

    private static long? SumVinFromWatched(JsonElement tx, string watched)
    {
        if (!tx.TryGetProperty("vin", out var vin) || vin.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        long sum = 0;
        var any = false;
        foreach (var input in vin.EnumerateArray())
        {
            if (!input.TryGetProperty("prevout", out var prevout))
            {
                continue;
            }

            var from = OptionalString(prevout, "scriptpubkey_address");
            if (from is null || !AddressEquals(from, watched))
            {
                continue;
            }

            var value = ReadSatoshi(prevout, "value");
            if (value is null)
            {
                return null;
            }

            sum += value.Value;
            any = true;
        }

        return any ? sum : 0;
    }

    private static long? SumAllVout(JsonElement tx)
    {
        if (!tx.TryGetProperty("vout", out var vout) || vout.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        long sum = 0;
        foreach (var output in vout.EnumerateArray())
        {
            var value = ReadSatoshi(output, "value");
            if (value is null)
            {
                return null;
            }

            sum += value.Value;
        }

        return sum;
    }

    private static string? ResolveIncomingSender(JsonElement tx, string watched)
    {
        if (!tx.TryGetProperty("vin", out var vin) || vin.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var input in vin.EnumerateArray())
        {
            if (!input.TryGetProperty("prevout", out var prevout))
            {
                continue;
            }

            var from = OptionalString(prevout, "scriptpubkey_address");
            if (from is not null && !AddressEquals(from, watched))
            {
                return from;
            }
        }

        return null;
    }

    private static string? ResolveOutgoingRecipient(JsonElement tx, string watched)
    {
        if (!tx.TryGetProperty("vout", out var vout) || vout.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var output in vout.EnumerateArray())
        {
            var to = OptionalString(output, "scriptpubkey_address");
            if (to is not null && !AddressEquals(to, watched))
            {
                return to;
            }
        }

        return watched;
    }

    private static bool? ReadSucceeded(JsonElement tx)
    {
        if (!tx.TryGetProperty("status", out var status) || status.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (status.TryGetProperty("confirmed", out var confirmed))
        {
            if (confirmed.ValueKind == JsonValueKind.True)
            {
                return true;
            }

            if (confirmed.ValueKind == JsonValueKind.False)
            {
                return false;
            }
        }

        return null;
    }

    private static long ReadBlockHeight(JsonElement tx)
    {
        if (tx.TryGetProperty("status", out var status)
            && status.TryGetProperty("block_height", out var heightElement)
            && heightElement.TryGetInt64(out var height))
        {
            return height;
        }

        return 0;
    }

    private static DateTimeOffset ReadTimestamp(JsonElement tx)
    {
        if (tx.TryGetProperty("status", out var status)
            && status.TryGetProperty("block_time", out var timeElement)
            && timeElement.TryGetInt64(out var unix))
        {
            return DateTimeOffset.FromUnixTimeSeconds(unix);
        }

        return DateTimeOffset.UnixEpoch;
    }

    private static long? ReadSatoshi(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out var valueElement))
        {
            return null;
        }

        if (valueElement.TryGetInt64(out var value))
        {
            return value;
        }

        if (valueElement.ValueKind == JsonValueKind.Number && valueElement.TryGetDecimal(out var decimalValue))
        {
            return (long)decimalValue;
        }

        return null;
    }

    private static bool AddressEquals(string left, string right) =>
        string.Equals(left.Trim(), right.Trim(), StringComparison.Ordinal);

    private static string RequiredString(JsonElement element, string property) =>
        OptionalString(element, property)
        ?? throw new InvalidOperationException($"Campo obrigatório ausente: {property}.");

    private static string? OptionalString(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = value.GetString();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }
}