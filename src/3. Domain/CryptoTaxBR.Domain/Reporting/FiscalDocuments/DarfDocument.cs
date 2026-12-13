using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Reporting.FiscalDocuments;

/// <summary>
/// Conteúdo estruturado para DARF de ganho de capital em cripto (lado nacional).
/// Não representa o arquivo ou layout oficial da Receita Federal.
/// </summary>
public sealed class DarfDocument
{
  private DarfDocument(
    Guid documentId,
    Guid monthlyTaxSummaryId,
    Guid ownerId,
    int competenceYear,
    int competenceMonth,
    string revenueCode,
    string revenueDescription,
    decimal principalAmountBrl,
    DateOnly dueDate,
    DateTimeOffset generatedAt)
  {
    DocumentId = documentId;
    MonthlyTaxSummaryId = monthlyTaxSummaryId;
    OwnerId = ownerId;
    CompetenceYear = competenceYear;
    CompetenceMonth = competenceMonth;
    RevenueCode = revenueCode;
    RevenueDescription = revenueDescription;
    PrincipalAmountBrl = principalAmountBrl;
    DueDate = dueDate;
    GeneratedAt = generatedAt;
  }

  public Guid DocumentId { get; }

  public Guid MonthlyTaxSummaryId { get; }

  public Guid OwnerId { get; }

  public int CompetenceYear { get; }

  public int CompetenceMonth { get; }

  public string RevenueCode { get; }

  public string RevenueDescription { get; }

  public decimal PrincipalAmountBrl { get; }

  public DateOnly DueDate { get; }

  public DateTimeOffset GeneratedAt { get; }

  public static DarfDocument CreateFromSummary(
    MonthlyTaxSummary summary,
    Guid documentId,
    DateTimeOffset generatedAt)
  {
    MonthlyTaxSummaryFiscalDocumentRules.EnsureNationalTaxDocumentAllowed(summary);

    var timestamp = Guard.Required(generatedAt, "TimestampRequired", "Generation timestamp is required.");
    var dueDate = BrazilianFiscalPaymentCalendar.GetMonthlyDarfDueDate(summary.Year, summary.Month);

    return new DarfDocument(
      Guard.Required(documentId, "DocumentIdRequired", "Document id is required."),
      summary.Id,
      summary.OwnerId,
      summary.Year,
      summary.Month,
      BrazilianFiscalRevenueCodes.GainOnCapitalCryptoNational,
      "Ganhos de capital — criptoativos (apuração nacional mensal)",
      summary.TaxDueNationalBrl,
      dueDate,
      timestamp);
  }
}