using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Networks;

internal static class AddressNormalizer
{
    public static string Normalize(string? address, NetworkFamily family)
    {
        var trimmed = Guard.Required(address, "AddressRequired", "Address is required.");
        if (trimmed.Contains(':', StringComparison.Ordinal))
        {
            throw new DomainException("AddressInvalid", "Address cannot contain ':'.");
        }

        return family == NetworkFamily.Evm
            ? trimmed.ToLowerInvariant()
            : trimmed;
    }
}
