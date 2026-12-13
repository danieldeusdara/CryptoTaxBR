namespace CryptoTaxBR.Domain.Tax;

public sealed class TaxCustodyClassificationPolicy
{
    public TaxCustodyClassificationPolicy(
        IReadOnlySet<string>? foreignExchangeImportSourceKeys = null,
        IReadOnlySet<string>? blockchainExplorerImportSourceKeys = null)
    {
        ForeignExchangeImportSourceKeys = foreignExchangeImportSourceKeys
            ?? Tax.ForeignExchangeImportSourceKeys.DefaultForeignExchangeKeys;
        BlockchainExplorerImportSourceKeys = blockchainExplorerImportSourceKeys
            ?? Tax.BlockchainExplorerImportSourceKeys.DefaultExplorerKeys;
    }

    public IReadOnlySet<string> ForeignExchangeImportSourceKeys { get; }

    public IReadOnlySet<string> BlockchainExplorerImportSourceKeys { get; }

    public static TaxCustodyClassificationPolicy Default { get; } = new();
}