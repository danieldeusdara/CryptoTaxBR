using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Reporting.FiscalDocuments;

/// <summary>
/// Conteúdo estruturado para apoio ao DeCripto (IN RFB nº 2.291/2026 — bases Exchange/Blockchain).
/// Não representa o arquivo oficial da Receita Federal.
/// </summary>
public sealed class DeCriptoReport
{
  private DeCriptoReport(
    Guid documentId,
    Guid monthlyTaxSummaryId,
    Guid ownerId,
    int year,
    int month,
    decimal baseExchangeBrl,
    decimal baseBlockchainBrl,
    decimal totalDisposalsExteriorBrl,
    int transactionCountExterior,
    decimal profitOrLossExteriorBrl,
    DateTimeOffset generatedAt)
  {
    DocumentId = documentId;
    MonthlyTaxSummaryId = monthlyTaxSummaryId;
    OwnerId = ownerId;
    Year = year;
    Month = month;
    BaseExchangeBrl = baseExchangeBrl;
    BaseBlockchainBrl = baseBlockchainBrl;
    TotalDisposalsExteriorBrl = totalDisposalsExteriorBrl;
    TransactionCountExterior = transactionCountExterior;
    ProfitOrLossExteriorBrl = profitOrLossExteriorBrl;
    GeneratedAt = generatedAt;
  }

  public Guid DocumentId { get; }

  public Guid MonthlyTaxSummaryId { get; }

  public Guid OwnerId { get; }

  public int Year { get; }

  public int Month { get; }

  public decimal BaseExchangeBrl { get; }

  public decimal BaseBlockchainBrl { get; }

  public decimal TotalDisposalsExteriorBrl { get; }

  public int TransactionCountExterior { get; }

  public decimal ProfitOrLossExteriorBrl { get; }

  public DateTimeOffset GeneratedAt { get; }

  public static DeCriptoReport CreateFromSummary(
    MonthlyTaxSummary summary,
    Guid documentId,
    DateTimeOffset generatedAt)
  {
    MonthlyTaxSummaryFiscalDocumentRules.EnsureDeCriptoReportAllowed(summary);

    var timestamp = Guard.Required(generatedAt, "TimestampRequired", "Generation timestamp is required.");

    return new DeCriptoReport(
      Guard.Required(documentId, "DocumentIdRequired", "Document id is required."),
      summary.Id,
      summary.OwnerId,
      summary.Year,
      summary.Month,
      summary.BaseIn2291ExchangeBrl ?? 0m,
      summary.BaseIn2291BlockchainBrl ?? 0m,
      summary.TotalDisposalsExteriorBrl,
      summary.TransactionCountExterior,
      summary.ProfitOrLossExteriorBrl,
      timestamp);
  }
}