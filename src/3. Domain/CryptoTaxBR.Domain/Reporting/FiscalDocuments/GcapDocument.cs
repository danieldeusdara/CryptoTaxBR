using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Tax;

namespace CryptoTaxBR.Domain.Reporting.FiscalDocuments;

/// <summary>
/// Conteúdo estruturado para GCAP (ganhos de capital — alienação nacional com IR devido).
/// Não representa o arquivo oficial da Receita Federal.
/// </summary>
public sealed class GcapDocument
{
  private GcapDocument(
    Guid documentId,
    Guid monthlyTaxSummaryId,
    Guid ownerId,
    int year,
    int month,
    decimal totalDisposalsBrl,
    int transactionCount,
    decimal totalFeesBrl,
    decimal profitOrLossBrl,
    decimal taxableGainBrl,
    decimal taxRatePercent,
    decimal taxDueBrl,
    DateTimeOffset generatedAt)
  {
    DocumentId = documentId;
    MonthlyTaxSummaryId = monthlyTaxSummaryId;
    OwnerId = ownerId;
    Year = year;
    Month = month;
    TotalDisposalsBrl = totalDisposalsBrl;
    TransactionCount = transactionCount;
    TotalFeesBrl = totalFeesBrl;
    ProfitOrLossBrl = profitOrLossBrl;
    TaxableGainBrl = taxableGainBrl;
    TaxRatePercent = taxRatePercent;
    TaxDueBrl = taxDueBrl;
    GeneratedAt = generatedAt;
  }

  public Guid DocumentId { get; }

  public Guid MonthlyTaxSummaryId { get; }

  public Guid OwnerId { get; }

  public int Year { get; }

  public int Month { get; }

  public decimal TotalDisposalsBrl { get; }

  public int TransactionCount { get; }

  public decimal TotalFeesBrl { get; }

  public decimal ProfitOrLossBrl { get; }

  public decimal TaxableGainBrl { get; }

  public decimal TaxRatePercent { get; }

  public decimal TaxDueBrl { get; }

  public DateTimeOffset GeneratedAt { get; }

  public static GcapDocument CreateFromSummary(
    MonthlyTaxSummary summary,
    Guid documentId,
    DateTimeOffset generatedAt)
  {
    MonthlyTaxSummaryFiscalDocumentRules.EnsureNationalTaxDocumentAllowed(summary);

    var timestamp = Guard.Required(generatedAt, "TimestampRequired", "Generation timestamp is required.");
    var taxableGain = PositiveGainOnly(summary.ProfitOrLossNationalBrl);

    return new GcapDocument(
      Guard.Required(documentId, "DocumentIdRequired", "Document id is required."),
      summary.Id,
      summary.OwnerId,
      summary.Year,
      summary.Month,
      summary.TotalDisposalsNationalBrl,
      summary.TransactionCountNational,
      summary.TotalFeesNationalBrl,
      summary.ProfitOrLossNationalBrl,
      taxableGain,
      summary.TaxRateNational,
      summary.TaxDueNationalBrl,
      timestamp);
  }

  private static decimal PositiveGainOnly(decimal profitOrLossBrl) =>
    profitOrLossBrl > 0m ? profitOrLossBrl : 0m;
}