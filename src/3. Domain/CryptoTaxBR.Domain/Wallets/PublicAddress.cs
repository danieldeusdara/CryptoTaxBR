using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Domain.Wallets;

public sealed record PublicAddress
{
    private PublicAddress(string value) => Value = value;

    public string Value { get; }

    public static PublicAddress Create(string address, NetworkFamily family) =>
        new(AddressNormalizer.Normalize(address, family));

    public static PublicAddress FromPersisted(string value) =>
        new(Guard.Required(value, "AddressRequired", "Address is required."));

    public override string ToString() => Value;
}
