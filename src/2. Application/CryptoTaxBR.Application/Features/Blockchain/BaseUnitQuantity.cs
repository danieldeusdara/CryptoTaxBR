using System.Globalization;

namespace CryptoTaxBR.Application.Features.Blockchain;

/// <summary>
/// Converts an integer base-unit string into decimal. Failure means the amount is unknown:
/// callers must not substitute zero.
/// </summary>
internal static class BaseUnitQuantity
{
    public static bool TryConvert(string? rawAmount, int? decimals, out decimal quantity)
    {
        quantity = default;
        if (rawAmount is null || decimals is null || decimals < 0 || decimals > 28)
        {
            return false;
        }

        var digits = rawAmount.Trim();
        if (digits.Length == 0 || !digits.All(char.IsAsciiDigit))
        {
            return false;
        }

        var trimmed = digits.TrimStart('0');
        if (trimmed.Length == 0)
        {
            quantity = 0m;
            return true;
        }

        if (trimmed.Length > 28)
        {
            return false;
        }

        var canonical = decimals == 0
            ? trimmed
            : trimmed.Length <= decimals
                ? "0." + trimmed.PadLeft(decimals.Value, '0')
                : string.Concat(trimmed.AsSpan(0, trimmed.Length - decimals.Value), ".", trimmed.AsSpan(trimmed.Length - decimals.Value));

        return decimal.TryParse(
            canonical,
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out quantity)
            && quantity >= 0m;
    }
}
