namespace CryptoTaxBR.Domain.Tax;

public enum TaxCustodyClassificationSource
{
    WalletScope = 1,
    ImportSource = 2,
    FallbackNational = 3,
    BlockchainExplorerSync = 4,
}