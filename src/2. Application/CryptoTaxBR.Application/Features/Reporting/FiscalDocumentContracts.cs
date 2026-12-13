namespace CryptoTaxBR.Application.Features.Reporting;

public sealed record FiscalDocumentPreviewLine(string Label, string Value);

public sealed record GcapDocumentResponse(
    Guid DocumentId,
    Guid MonthlyTaxSummaryId,
    int Year,
    int Month,
    decimal TotalDisposalsBrl,
    int TransactionCount,
    decimal TotalFeesBrl,
    decimal ProfitOrLossBrl,
    decimal TaxableGainBrl,
    decimal TaxRatePercent,
    decimal TaxDueBrl,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<FiscalDocumentPreviewLine> Preview,
    FiscalDocumentFileExport JsonFile);

public sealed record DarfDocumentResponse(
    Guid DocumentId,
    Guid MonthlyTaxSummaryId,
    int CompetenceYear,
    int CompetenceMonth,
    string RevenueCode,
    string RevenueDescription,
    decimal PrincipalAmountBrl,
    DateOnly DueDate,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<FiscalDocumentPreviewLine> Preview,
    FiscalDocumentFileExport JsonFile);

public sealed record DeCriptoReportResponse(
    Guid DocumentId,
    Guid MonthlyTaxSummaryId,
    int Year,
    int Month,
    decimal BaseExchangeBrl,
    decimal BaseBlockchainBrl,
    decimal TotalDisposalsExteriorBrl,
    int TransactionCountExterior,
    decimal ProfitOrLossExteriorBrl,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<FiscalDocumentPreviewLine> Preview,
    FiscalDocumentFileExport JsonFile);

public sealed record GenerateFiscalDocumentCommand(Guid OwnerId, int Year, int Month);