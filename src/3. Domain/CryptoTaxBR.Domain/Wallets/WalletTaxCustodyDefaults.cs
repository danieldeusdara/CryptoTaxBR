using CryptoTaxBR.Domain.Tax;

namespace CryptoTaxBR.Domain.Wallets;

public static class WalletTaxCustodyDefaults
{
    public static TaxCustodyScope RecommendedScopeForNewWallet(WalletType walletType) =>
        walletType switch
        {
            WalletType.Hardware or WalletType.Software or WalletType.SmartContract
                => TaxCustodyScope.Blockchain,
            WalletType.Custodial or WalletType.Unknown => TaxCustodyScope.Unspecified,
            _ => TaxCustodyScope.Unspecified,
        };
}