using System.Globalization;

namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// Opaque cursor for Helius address history with <c>sort-order=asc</c> and <c>after-signature</c>.
/// </summary>
public sealed record HeliusSyncCursor(int PageSize, string? AfterSignature)
{
    public static HeliusSyncCursor Initial(int pageSize) => new(pageSize, AfterSignature: null);

    public string Format()
    {
        var suffix = string.IsNullOrEmpty(AfterSignature) ? string.Empty : Uri.EscapeDataString(AfterSignature);
        return string.Create(CultureInfo.InvariantCulture, $"v1|{PageSize}|a:{suffix}");
    }

    public static bool TryParse(string text, int configuredPageSize, out HeliusSyncCursor cursor)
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
            || !parts[2].StartsWith("a:", StringComparison.Ordinal))
        {
            return false;
        }

        var encoded = parts[2][2..];
        string? after = string.IsNullOrEmpty(encoded) ? null : Uri.UnescapeDataString(encoded);
        if (storedPageSize != configuredPageSize)
        {
            cursor = new HeliusSyncCursor(configuredPageSize, after);
            return true;
        }

        cursor = new HeliusSyncCursor(storedPageSize, after);
        return true;
    }
}