using CryptoTaxBR.Domain.Tax;
using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Application.Features.Reporting;

internal sealed record IrpfPositionCustodyMetadata(
    string CountryLocation,
    bool IsSelfCustodian);

internal static class IrpfPositionCustodyMetadataResolver
{
    public static IrpfPositionCustodyMetadata Resolve(Wallet? wallet, string? importOriginLabel)
    {
        if (IsBlockchainOrigin(importOriginLabel))
        {
            return new IrpfPositionCustodyMetadata("Brasil", IsSelfCustodian: true);
        }

        if (wallet is null)
        {
            return new IrpfPositionCustodyMetadata("Brasil", IsSelfCustodian: false);
        }

        return wallet.TaxCustodyScope switch
        {
            TaxCustodyScope.Blockchain => new IrpfPositionCustodyMetadata("Brasil", true),
            TaxCustodyScope.Exterior => new IrpfPositionCustodyMetadata("Exterior", false),
            TaxCustodyScope.National => new IrpfPositionCustodyMetadata("Brasil", false),
            TaxCustodyScope.Unspecified when wallet.WalletType is WalletType.Hardware or WalletType.Software =>
                new IrpfPositionCustodyMetadata("Brasil", true),
            TaxCustodyScope.Unspecified when wallet.WalletType is WalletType.Custodial =>
                new IrpfPositionCustodyMetadata("Brasil", false),
            _ => new IrpfPositionCustodyMetadata("Brasil", false),
        };
    }

    private static bool IsBlockchainOrigin(string? importOriginLabel) =>
        string.Equals(importOriginLabel, "Blockchain", StringComparison.OrdinalIgnoreCase);
}