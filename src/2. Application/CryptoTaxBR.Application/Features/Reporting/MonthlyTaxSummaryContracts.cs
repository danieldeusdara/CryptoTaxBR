using CryptoTaxBR.Domain.Reporting;

namespace CryptoTaxBR.Application.Features.Reporting;

public sealed record MonthlyTaxSummaryResponse(
    Guid Id,
    Guid OwnerId,
    int Year,
    int Month,
    MonthlyTaxSummaryStatus Status,
    decimal TotalDisposalsNationalBrl,
    int TransactionCountNational,
    decimal TotalFeesNationalBrl,
    decimal ProfitOrLossNationalBrl,
    decimal TaxRateNational,
    decimal TaxDueNationalBrl,
    decimal TotalDisposalsExteriorBrl,
    int TransactionCountExterior,
    decimal TotalFeesExteriorBrl,
    decimal ProfitOrLossExteriorBrl,
    decimal AccumulatedProfitOrLossExteriorBrl,
    decimal TaxDueExteriorBrl,
    decimal? BaseIn2291ExchangeBrl,
    decimal? BaseIn2291BlockchainBrl,
    string? GcapDocumentId,
    string? DarfDocumentId,
    DateTimeOffset? CalculatedAt,
    DateTimeOffset? DeliveredAt,
    bool CanGenerateNationalFiscalDocuments,
    bool CanGenerateDeCriptoReport);

public sealed record ListMonthlyTaxSummariesQuery(Guid OwnerId);

public sealed record CalculateMonthlyTaxSummariesCommand(Guid OwnerId, int? Year = null, int? Month = null);

public sealed record RecalculateMonthlyTaxSummaryCommand(Guid OwnerId, int Year, int Month);