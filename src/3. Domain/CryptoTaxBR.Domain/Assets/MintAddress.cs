using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Domain.Assets;

public sealed record MintAddress
{
    private MintAddress(string value) => Value = value;

    public string Value { get; }

    public static MintAddress Create(string address, NetworkFamily family) =>
        new(AddressNormalizer.Normalize(address, family));

    public static MintAddress FromPersisted(string value) =>
        new(Guard.Required(value, "AddressRequired", "Mint address is required."));

    public override string ToString() => Value;
}
