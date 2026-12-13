namespace CryptoTaxBR.Domain.Tax;

public sealed record TaxCustodyClassificationResult(
    TaxCustodyScope Scope,
    TaxCustodyClassificationSource Source,
    string? WarningMessage)
{
    public TaxCustodyScope MonthlyTaxScope => TaxCustodyScopeRules.ForMonthlyTaxAggregation(Scope);
}