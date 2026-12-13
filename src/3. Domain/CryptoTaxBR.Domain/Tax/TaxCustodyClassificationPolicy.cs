namespace CryptoTaxBR.Domain.Tax;

public sealed class TaxCustodyClassificationPolicy
{
    public TaxCustodyClassificationPolicy(IReadOnlySet<string>? foreignExchangeImportSourceKeys = null)
    {
        ForeignExchangeImportSourceKeys = foreignExchangeImportSourceKeys
            ?? Tax.ForeignExchangeImportSourceKeys.DefaultForeignExchangeKeys;
    }

    public IReadOnlySet<string> ForeignExchangeImportSourceKeys { get; }

    public static TaxCustodyClassificationPolicy Default { get; } = new();
}