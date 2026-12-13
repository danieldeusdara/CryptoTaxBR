using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Tax;

namespace CryptoTaxBR.Domain.Reporting.FiscalDocuments;

public static class MonthlyTaxSummaryFiscalDocumentRules
{
  public static void EnsureNationalTaxDocumentAllowed(MonthlyTaxSummary summary)
  {
    EnsureSummaryCalculated(summary);

    if (summary.TaxDueNationalBrl <= 0m)
    {
      throw new DomainException(
        "FiscalDocumentNotApplicable",
        "GCAP e DARF nacional só se aplicam quando há IR devido no mês (lado nacional).");
    }
  }

  public static void EnsureDeCriptoReportAllowed(MonthlyTaxSummary summary)
  {
    EnsureSummaryCalculated(summary);

    if (!BrazilianIndividualCryptoTaxRules.AppliesIn2291MonthlyBases(summary.Year, summary.Month))
    {
      throw new DomainException(
        "FiscalDocumentNotApplicable",
        "DeCripto só se aplica a partir de julho/2026.");
    }

    if (!RequiresIn2291BaseReporting(summary))
    {
      throw new DomainException(
        "FiscalDocumentNotApplicable",
        "DeCripto não é exigido para este período: não há base IN 2291 (Exchange/Blockchain) apurada.");
    }
  }

  public static bool CanGenerateNationalTaxDocuments(MonthlyTaxSummary summary) =>
    IsSummaryCalculated(summary) && summary.TaxDueNationalBrl > 0m;

  public static bool CanGenerateDeCriptoReport(MonthlyTaxSummary summary) =>
    IsSummaryCalculated(summary)
    && BrazilianIndividualCryptoTaxRules.AppliesIn2291MonthlyBases(summary.Year, summary.Month)
    && RequiresIn2291BaseReporting(summary);

  private static bool RequiresIn2291BaseReporting(MonthlyTaxSummary summary) =>
    summary.BaseIn2291ExchangeBrl is not null
    || summary.BaseIn2291BlockchainBrl is not null;

  private static void EnsureSummaryCalculated(MonthlyTaxSummary summary)
  {
    if (!IsSummaryCalculated(summary))
    {
      throw new DomainException(
        "SummaryNotCalculated",
        "Calcule o resumo mensal fiscal antes de gerar documentos.");
    }
  }

  private static bool IsSummaryCalculated(MonthlyTaxSummary summary) =>
    summary.Status is MonthlyTaxSummaryStatus.Calculated
      or MonthlyTaxSummaryStatus.Delivered
      or MonthlyTaxSummaryStatus.Sent;
}