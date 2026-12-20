using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Application.Features.Accounting;
using CryptoTaxBR.Application.Features.Reporting;
using CryptoTaxBR.Application.Features.Wallets;
using CryptoTaxBR.Domain.Accounting;
using CryptoTaxBR.Domain.Tax;

namespace CryptoTaxBR.Application.Features.Dashboard;

public sealed class GetDashboardHandler(
    ListMonthlyTaxSummariesHandler listSummaries,
    GenerateIrpfAssetPositionsHandler generateIrpfPositions,
    ListWalletsHandler listWallets,
    ITransactionRepository transactions,
    IAssetRepository assets,
    TimeProvider timeProvider)
{
    private readonly WeightedAverageAccountingEngine _accountingEngine = new();

    public async Task<Result<GetDashboardResponse>> HandleAsync(
        GetDashboardQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var summariesResult = await listSummaries.HandleAsync(
            new ListMonthlyTaxSummariesQuery(query.OwnerId),
            cancellationToken);
        if (!summariesResult.IsSuccess)
        {
            return Result<GetDashboardResponse>.Failure(
                summariesResult.Error!.Code,
                summariesResult.Error.Message);
        }

        var summaries = summariesResult.Value!;
        var currentCalendarYear = timeProvider.GetUtcNow().Year;
        var yearsWithData = summaries.Select(item => item.Year).Distinct().ToList();
        var displayYear = DashboardFiscalYearSelector.SelectDisplayYear(yearsWithData, currentCalendarYear);

        DashboardYearFiscalSummary? fiscalSummary = null;
        if (displayYear is int year)
        {
            var yearRows = summaries.Where(item => item.Year == year).ToList();
            fiscalSummary = new DashboardYearFiscalSummary(
                year,
                year == currentCalendarYear,
                yearRows.Sum(item => item.TotalDisposalsNationalBrl),
                yearRows.Sum(item => item.TotalDisposalsExteriorBrl),
                yearRows.Sum(item => item.ProfitOrLossNationalBrl + item.ProfitOrLossExteriorBrl),
                yearRows.Sum(item => item.TaxDueNationalBrl + item.TaxDueExteriorBrl));
        }

        var walletsResult = await listWallets.HandleAsync(
            new ListWalletsQuery(query.OwnerId),
            cancellationToken);
        if (!walletsResult.IsSuccess)
        {
            return Result<GetDashboardResponse>.Failure(
                walletsResult.Error!.Code,
                walletsResult.Error.Message);
        }

        var walletsWithoutScope = walletsResult.Value!
            .Count(wallet => wallet.IsActive && wallet.TaxCustodyScope == TaxCustodyScope.Unspecified);

        var incompleteTransactionCount = await CountIncompleteDisposalTransactionsAsync(
            query.OwnerId,
            cancellationToken);

        var irpfYear = currentCalendarYear - 1;
        var irpfResult = await generateIrpfPositions.HandleAsync(
            new GenerateIrpfAssetPositionsCommand(query.OwnerId, irpfYear),
            cancellationToken);

        DashboardAssetPositionSummary? assetPosition = null;
        if (irpfResult.IsSuccess && irpfResult.Value is not null)
        {
            var irpf = irpfResult.Value;
            assetPosition = new DashboardAssetPositionSummary(
                irpf.Year,
                irpf.ReferenceDate,
                irpf.Positions.Count,
                irpf.TotalAcquisitionValueBrl);
        }

        return Result<GetDashboardResponse>.Success(
            new GetDashboardResponse(
                fiscalSummary,
                assetPosition,
                new DashboardAlerts(incompleteTransactionCount, walletsWithoutScope)));
    }

    private async Task<int> CountIncompleteDisposalTransactionsAsync(
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        var transactionList = await transactions.ListByOwnerAsync(ownerId, cancellationToken);
        var assetList = await assets.ListAsync(cancellationToken);
        var assetsById = assetList.ToDictionary(asset => asset.Id);
        var now = timeProvider.GetUtcNow();

        var engineResult = _accountingEngine.Calculate(
            ownerId,
            Guid.NewGuid(),
            transactionList,
            assetsById,
            periodStart: null,
            periodEnd: null,
            now);

        return engineResult.Disposals
            .Where(disposal => disposal.CalculationStatus == DisposalCalculationStatus.Incomplete)
            .Select(disposal => disposal.TransactionId)
            .Distinct()
            .Count();
    }
}