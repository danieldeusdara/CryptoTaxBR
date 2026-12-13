using System.Globalization;

namespace CryptoTaxBR.Infrastructure.Blockchain;

public sealed record EtherscanStreamCursor(long StartBlock, int Page, long HighWater);

/// <summary>
/// Opaque per-address cursor for Etherscan account pagination.
/// Native transfers and token transfers advance independently.
/// A finished page moves the start block to the highest seen block plus one.
/// A truncated page keeps the start block and continues at the next page, so a later sync does not skip or restart at the first page.
/// </summary>
public sealed record EtherscanSyncCursor(
    EtherscanStreamCursor Native,
    EtherscanStreamCursor Tokens,
    int PageSize)
{
    public static EtherscanSyncCursor Initial(int pageSize) =>
        new(new EtherscanStreamCursor(0, 1, -1), new EtherscanStreamCursor(0, 1, -1), pageSize);

    public string Format() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"v1|{PageSize}|n:{Native.StartBlock}:{Native.Page}:{Native.HighWater}|t:{Tokens.StartBlock}:{Tokens.Page}:{Tokens.HighWater}");

    public static bool TryParse(string text, int configuredPageSize, out EtherscanSyncCursor cursor)
    {
        cursor = Initial(configuredPageSize);
        if (configuredPageSize < 1)
        {
            return false;
        }

        var parts = text.Split('|');
        if (parts.Length != 4
            || !string.Equals(parts[0], "v1", StringComparison.Ordinal)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var storedPageSize)
            || !TryParseStream(parts[2], "n", out var native)
            || !TryParseStream(parts[3], "t", out var tokens))
        {
            return false;
        }

        if (storedPageSize != configuredPageSize)
        {
            cursor = new EtherscanSyncCursor(Rewind(native), Rewind(tokens), configuredPageSize);
            return true;
        }

        cursor = new EtherscanSyncCursor(native, tokens, storedPageSize);
        return true;
    }

    public static EtherscanStreamCursor Advance(
        EtherscanStreamCursor current,
        IReadOnlyList<long> blockNumbers,
        int pagesFetched,
        bool reachedEnd)
    {
        if (pagesFetched < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pagesFetched));
        }

        var high = current.HighWater;
        if (blockNumbers.Count > 0)
        {
            high = Math.Max(high, blockNumbers.Max());
        }

        if (!reachedEnd)
        {
            return new EtherscanStreamCursor(current.StartBlock, current.Page + pagesFetched, high);
        }

        if (high < 0)
        {
            return new EtherscanStreamCursor(current.StartBlock, 1, -1);
        }

        return new EtherscanStreamCursor(high + 1, 1, high);
    }

    private static EtherscanStreamCursor Rewind(EtherscanStreamCursor stream) =>
        stream.HighWater < 0
            ? new EtherscanStreamCursor(0, 1, -1)
            : new EtherscanStreamCursor(stream.HighWater, 1, stream.HighWater);

    private static bool TryParseStream(string text, string prefix, out EtherscanStreamCursor stream)
    {
        stream = new EtherscanStreamCursor(0, 1, -1);
        var parts = text.Split(':');
        if (parts.Length != 4
            || !string.Equals(parts[0], prefix, StringComparison.Ordinal)
            || !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var startBlock)
            || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var page)
            || !long.TryParse(parts[3], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var highWater))
        {
            return false;
        }

        if (startBlock < 0 || page < 1 || highWater < -1)
        {
            return false;
        }

        stream = new EtherscanStreamCursor(startBlock, page, highWater);
        return true;
    }
}
