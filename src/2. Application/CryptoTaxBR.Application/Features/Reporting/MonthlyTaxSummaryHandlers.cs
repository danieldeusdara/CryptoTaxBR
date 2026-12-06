using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Reporting;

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
            summary.DeliveredAt);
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

public sealed class RecalculateMonthlyTaxSummaryHandler(IOwnerProfileRepository owners)
{
    public async Task<Result<MonthlyTaxSummaryResponse>> HandleAsync(
        RecalculateMonthlyTaxSummaryCommand command,
        CancellationToken cancellationToken)
    {
        if (!await owners.ExistsAsync(command.OwnerId, cancellationToken))
        {
            return Result<MonthlyTaxSummaryResponse>.Failure("OwnerNotFound", "Owner profile was not found.");
        }

        return Result<MonthlyTaxSummaryResponse>.Failure(
            "TaxCalculationNotImplemented",
            "O recálculo fiscal ainda não está implementado.");
    }
}