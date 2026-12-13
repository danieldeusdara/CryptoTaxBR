using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Reporting;
using CryptoTaxBR.Domain.Reporting.FiscalDocuments;

namespace CryptoTaxBR.Application.Features.Reporting;

internal static class MonthlyTaxSummaryMapper
{
    public static MonthlyTaxSummaryResponse ToResponse(MonthlyTaxSummary summary) =>
        new(
            summary.Id,
            summary.OwnerId,
            summary.Year,
            summary.Month,
            summary.Status,
            summary.TotalDisposalsNationalBrl,
            summary.TransactionCountNational,
            summary.TotalFeesNationalBrl,
            summary.ProfitOrLossNationalBrl,
            summary.TaxRateNational,
            summary.TaxDueNationalBrl,
            summary.TotalDisposalsExteriorBrl,
            summary.TransactionCountExterior,
            summary.TotalFeesExteriorBrl,
            summary.ProfitOrLossExteriorBrl,
            summary.AccumulatedProfitOrLossExteriorBrl,
            summary.TaxDueExteriorBrl,
            summary.BaseIn2291ExchangeBrl,
            summary.BaseIn2291BlockchainBrl,
            summary.GcapDocumentId,
            summary.DarfDocumentId,
            summary.CalculatedAt,
            summary.DeliveredAt,
            MonthlyTaxSummaryFiscalDocumentRules.CanGenerateNationalTaxDocuments(summary),
            MonthlyTaxSummaryFiscalDocumentRules.CanGenerateDeCriptoReport(summary));
}

public sealed class ListMonthlyTaxSummariesHandler(IMonthlyTaxSummaryRepository summaries)
{
    public async Task<Result<IReadOnlyList<MonthlyTaxSummaryResponse>>> HandleAsync(
        ListMonthlyTaxSummariesQuery query,
        CancellationToken cancellationToken)
    {
        var items = await summaries.ListByOwnerAsync(query.OwnerId, cancellationToken);
        return Result<IReadOnlyList<MonthlyTaxSummaryResponse>>.Success(
            items.Select(MonthlyTaxSummaryMapper.ToResponse).ToList());
    }
}
