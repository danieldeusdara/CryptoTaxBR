using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Domain.Assets;

public sealed record ContractAddress
{
    private ContractAddress(string value) => Value = value;

    public string Value { get; }

    public static ContractAddress Create(string address, NetworkFamily family) =>
        new(AddressNormalizer.Normalize(address, family));

    public static ContractAddress FromPersisted(string value) =>
        new(Guard.Required(value, "AddressRequired", "Contract address is required."));

    public override string ToString() => Value;
}
