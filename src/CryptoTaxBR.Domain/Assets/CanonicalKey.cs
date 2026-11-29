using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Domain.Assets;

/// <summary>
/// Stable asset identity. A symbol is never sufficient.
/// Native: native:{networkKey}:{identifier}. Token: token:{networkKey}:{address}.
/// Exchange: exchange:{provider}:{providerAssetId}. Fiat: fiat:{ISO currency}.
/// </summary>
public sealed record CanonicalKey
{
    private CanonicalKey(string value) => Value = value;

    public string Value { get; }

    public static CanonicalKey ForNative(NetworkKey networkKey, string nativeAssetIdentifier)
    {
        ArgumentNullException.ThrowIfNull(networkKey);
        var identifier = Guard.Required(
                nativeAssetIdentifier,
                "NativeAssetIdentifierRequired",
                "Native asset identifier is required.")
            .ToLowerInvariant();
        RejectSeparator(identifier);
        if (!identifier.All(static character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-'))
        {
            throw new DomainException(
                "NativeAssetIdentifierInvalid",
                "Native asset identifier contains unsupported characters.");
        }

        return new CanonicalKey($"native:{networkKey.Value}:{identifier}");
    }

    public static CanonicalKey ForToken(NetworkKey networkKey, string normalizedAddress)
    {
        ArgumentNullException.ThrowIfNull(networkKey);
        var address = Guard.Required(
            normalizedAddress,
            "TokenAddressRequired",
            "Token contract or mint address is required.");
        RejectSeparator(address);
        return new CanonicalKey($"token:{networkKey.Value}:{address}");
    }

    public static CanonicalKey ForExchangeAsset(string providerNamespace, string providerAssetId)
    {
        var provider = Guard.Required(providerNamespace, "ProviderNamespaceRequired", "Provider namespace is required.")
            .ToLowerInvariant();
        if (!SlugRules.IsValid(provider))
        {
            throw new DomainException(
                "ProviderNamespaceInvalid",
                "Provider namespace must be a lowercase slug, for example binance.");
        }

        var assetId = Guard.Required(providerAssetId, "ProviderAssetIdRequired", "Provider asset id is required.");
        RejectSeparator(assetId);
        return new CanonicalKey($"exchange:{provider}:{assetId}");
    }

    public static CanonicalKey ForFiat(string currencyCode)
    {
        var code = Guard.Required(currencyCode, "CurrencyCodeRequired", "Fiat currency code is required.")
            .ToUpperInvariant();
        if (code.Length != 3 || !code.All(char.IsLetter))
        {
            throw new DomainException(
                "CurrencyCodeInvalid",
                "Fiat currency code must be a three-letter ISO code.");
        }

        return new CanonicalKey($"fiat:{code}");
    }

    public static CanonicalKey FromPersisted(string value)
    {
        var key = Guard.Required(value, "CanonicalKeyRequired", "Canonical key is required.");
        return new CanonicalKey(key);
    }

    public override string ToString() => Value;

    private static void RejectSeparator(string value)
    {
        if (value.Contains(':', StringComparison.Ordinal))
        {
            throw new DomainException("CanonicalKeyInvalid", "Canonical key components cannot contain ':'.");
        }
    }
}
