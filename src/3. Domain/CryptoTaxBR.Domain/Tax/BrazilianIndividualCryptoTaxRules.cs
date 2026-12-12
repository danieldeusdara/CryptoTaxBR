namespace CryptoTaxBR.Domain.Tax;

/// <summary>
/// Regras simplificadas de IRPF sobre ganho de capital em cripto (pessoa física), para exibição mensal.
/// Fontes internas devem ser versionadas em documentação fiscal antes de ampliar o escopo.
/// </summary>
public static class BrazilianIndividualCryptoTaxRules
{
    public const decimal NationalMonthlyDisposalExemptionBrl = 35_000m;

    public const decimal StandardGainTaxRate = 0.15m;

    public const decimal StandardGainTaxRatePercent = 15m;

    public const int In2291ReportingStartYear = 2026;

    public const int In2291ReportingStartMonth = 7;

    public static bool AppliesIn2291MonthlyBases(int year, int month) =>
        year > In2291ReportingStartYear
        || (year == In2291ReportingStartYear && month >= In2291ReportingStartMonth);

    public static (decimal TaxRatePercent, decimal TaxDueBrl) CalculateNationalMonthlyTax(
        decimal totalDisposalsBrl,
        decimal profitOrLossBrl)
    {
        if (totalDisposalsBrl <= NationalMonthlyDisposalExemptionBrl)
        {
            return (0m, 0m);
        }

        var taxableGain = PositiveGainOnly(profitOrLossBrl);
        return (StandardGainTaxRatePercent, RoundTax(taxableGain * StandardGainTaxRate));
    }

    public static decimal CalculateExteriorMonthlyTax(decimal profitOrLossBrl) =>
        RoundTax(PositiveGainOnly(profitOrLossBrl) * StandardGainTaxRate);

    private static decimal PositiveGainOnly(decimal profitOrLossBrl) =>
        profitOrLossBrl > 0m ? profitOrLossBrl : 0m;

    private static decimal RoundTax(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}