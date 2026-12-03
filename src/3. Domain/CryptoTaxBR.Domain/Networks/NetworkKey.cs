using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Networks;

public sealed record NetworkKey
{
    private NetworkKey(string value) => Value = value;

    public string Value { get; }

    public static NetworkKey Create(string value)
    {
        var slug = Guard.Required(value, "NetworkKeyRequired", "Network key is required.").ToLowerInvariant();
        if (!SlugRules.IsValid(slug))
        {
            throw new DomainException(
                "NetworkKeyInvalid",
                "Network key must be a lowercase slug, for example ethereum-mainnet.");
        }

        return new NetworkKey(slug);
    }

    public static NetworkKey FromPersisted(string value)
    {
        var key = Guard.Required(value, "NetworkKeyRequired", "Network key is required.");
        return new NetworkKey(key);
    }

    public override string ToString() => Value;
}
