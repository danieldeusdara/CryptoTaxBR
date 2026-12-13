using System.Globalization;

namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// Opaque cursor for Esplora address history: backfill older pages via <c>/txs/{last_seen}</c>,
/// then forward tail via <c>/txs/chain/{head}</c>.
/// </summary>
public sealed record BlockstreamSyncCursor(int PageSize, BlockstreamSyncPhase Phase, string? Txid)
{
    public static BlockstreamSyncCursor Initial(int pageSize) =>
        new(pageSize, BlockstreamSyncPhase.Backfill, Txid: null);

    public string Format()
    {
        var phase = Phase == BlockstreamSyncPhase.Backfill ? 'b' : 'h';
        var encoded = string.IsNullOrEmpty(Txid) ? string.Empty : Uri.EscapeDataString(Txid);
        return string.Create(CultureInfo.InvariantCulture, $"v1|{PageSize}|{phase}:{encoded}");
    }

    public static bool TryParse(string text, int configuredPageSize, out BlockstreamSyncCursor cursor)
    {
        cursor = Initial(configuredPageSize);
        if (configuredPageSize < 1)
        {
            return false;
        }

        var parts = text.Split('|', 3);
        if (parts.Length != 3
            || !string.Equals(parts[0], "v1", StringComparison.Ordinal)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var storedPageSize)
            || parts[2].Length < 2
            || parts[2][1] != ':')
        {
            return false;
        }

        var phase = parts[2][0] switch
        {
            'b' => BlockstreamSyncPhase.Backfill,
            'h' => BlockstreamSyncPhase.Tail,
            _ => (BlockstreamSyncPhase?)null,
        };
        if (phase is null)
        {
            return false;
        }

        var encoded = parts[2][2..];
        string? txid = string.IsNullOrEmpty(encoded) ? null : Uri.UnescapeDataString(encoded);
        var pageSize = storedPageSize != configuredPageSize ? configuredPageSize : storedPageSize;
        cursor = new BlockstreamSyncCursor(pageSize, phase.Value, txid);
        return true;
    }
}

public enum BlockstreamSyncPhase
{
    Backfill = 1,
    Tail = 2,
}