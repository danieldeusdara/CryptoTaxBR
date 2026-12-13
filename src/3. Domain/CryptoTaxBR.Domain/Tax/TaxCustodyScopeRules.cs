namespace CryptoTaxBR.Domain.Tax;

public static class TaxCustodyScopeRules
{
    /// <summary>
    /// Agrupa alienações para o resumo mensal (Nacional vs Exterior) sem alterar alíquotas ou isenções.
    /// </summary>
    public static TaxCustodyScope ForMonthlyTaxAggregation(TaxCustodyScope classifiedScope) =>
        classifiedScope switch
        {
            TaxCustodyScope.Exterior => TaxCustodyScope.Exterior,
            TaxCustodyScope.Blockchain or TaxCustodyScope.National or TaxCustodyScope.Unspecified
                => TaxCustodyScope.National,
            _ => TaxCustodyScope.National,
        };

    public static bool IsWalletScopeConfigured(TaxCustodyScope walletScope) =>
        walletScope is not TaxCustodyScope.Unspecified;
}