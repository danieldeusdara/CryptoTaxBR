using System.Globalization;

namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// Opaque cursor for NearBlocks account history (<c>txns-only</c> + <c>ft-txns</c>) with <c>order=asc</c>.
/// </summary>
public sealed record NearSyncCursor(int PageSize, string? NativeCursor, string? FtCursor)
{
    public static NearSyncCursor Initial(int pageSize) => new(pageSize, NativeCursor: null, FtCursor: null);

    public string Format()
    {
        var native = string.IsNullOrEmpty(NativeCursor) ? string.Empty : Uri.EscapeDataString(NativeCursor);
        var ft = string.IsNullOrEmpty(FtCursor) ? string.Empty : Uri.EscapeDataString(FtCursor);
        return string.Create(CultureInfo.InvariantCulture, $"v1|{PageSize}|n:{native}|f:{ft}");
    }

    public static bool TryParse(string text, int configuredPageSize, out NearSyncCursor cursor)
    {
        cursor = Initial(configuredPageSize);
        if (configuredPageSize < 1)
        {
            return false;
        }

        var parts = text.Split('|', 4);
        if (parts.Length != 4
            || !string.Equals(parts[0], "v1", StringComparison.Ordinal)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var storedPageSize)
            || !parts[2].StartsWith("n:", StringComparison.Ordinal)
            || !parts[3].StartsWith("f:", StringComparison.Ordinal))
        {
            return false;
        }

        var nativeEncoded = parts[2][2..];
        var ftEncoded = parts[3][2..];
        string? native = string.IsNullOrEmpty(nativeEncoded) ? null : Uri.UnescapeDataString(nativeEncoded);
        string? ft = string.IsNullOrEmpty(ftEncoded) ? null : Uri.UnescapeDataString(ftEncoded);
        var pageSize = storedPageSize == configuredPageSize ? storedPageSize : configuredPageSize;
        cursor = new NearSyncCursor(pageSize, native, ft);
        return true;
    }
}