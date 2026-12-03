using System.Text.RegularExpressions;

namespace CryptoTaxBR.Domain.Networks;

internal static partial class SlugRules
{
    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    public static bool IsValid(string value) => Pattern().IsMatch(value);
}
