using System.Globalization;
using System.Text.RegularExpressions;

namespace CryptoTaxBR.Infrastructure.Importers;

internal static partial class BinanceQuantityParser
{
    private static readonly Regex QuantityWithAsset = QuantityRegex();

    public static bool TryParse(string? text, out decimal quantity, out string? asset)
    {
        quantity = 0m;
        asset = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var value = text.Trim();
        var match = QuantityWithAsset.Match(value);
        if (match.Success)
        {
            quantity = ParseDecimal(match.Groups[1].Value);
            asset = match.Groups[2].Value.ToUpperInvariant();
            return true;
        }

        if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out quantity))
        {
            return true;
        }

        return false;
    }

    public static bool TryParseDecimal(string? text, out decimal value) =>
        decimal.TryParse(
            text?.Trim(),
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out value);

    private static decimal ParseDecimal(string text) =>
        decimal.Parse(text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^([\d.,]+)\s*([A-Za-z0-9]+)$", RegexOptions.CultureInvariant)]
    private static partial Regex QuantityRegex();
}