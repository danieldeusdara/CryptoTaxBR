using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Accounting;

namespace CryptoTaxBR.Application.Features.Accounting;

public sealed class CalculateAccountingHandler(
    ITransactionRepository transactions,
    IAssetRepository assets,
    IAccountingRepository accounting,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private readonly WeightedAverageAccountingEngine _engine = new();

    public Task<Result<CalculateAccountingResponse>> HandleAsync(
        CalculateAccountingCommand command,
        CancellationToken cancellationToken) =>
        Result<CalculateAccountingResponse>.CatchDomainAsync(() => CalculateAsync(command, cancellationToken));

    private async Task<Result<CalculateAccountingResponse>> CalculateAsync(
        CalculateAccountingCommand command,
        CancellationToken cancellationToken)
    {
        if (command.PeriodStart is not null
            && command.PeriodEnd is not null
            && command.PeriodStart > command.PeriodEnd)
        {
            return Result<CalculateAccountingResponse>.Failure(
                "PeriodInvalid",
                "Period start cannot be after period end.");
        }

        var transactionList = await transactions.ListByOwnerAsync(command.OwnerId, cancellationToken);
        var assetList = await assets.ListAsync(cancellationToken);
        var assetsById = assetList.ToDictionary(asset => asset.Id);

        var now = timeProvider.GetUtcNow();
        var runId = Guid.NewGuid();
        var engineResult = _engine.Calculate(
            command.OwnerId,
            runId,
            transactionList,
            assetsById,
            command.PeriodStart,
            command.PeriodEnd,
            now);

        await accounting.DeleteByOwnerAsync(command.OwnerId, cancellationToken);
        var lotsToPersist = engineResult.Lots
            .Where(lot => lot.QuantityAcquired > 0m)
            .ToList();

        await accounting.AddCalculationAsync(
            engineResult.Run,
            lotsToPersist,
            engineResult.Disposals,
            engineResult.Allocations,
            engineResult.GainLosses,
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var symbolByAssetId = assetList.ToDictionary(asset => asset.Id, asset => asset.Symbol);
        var byAsset = BuildAssetSummaries(engineResult.GainLosses, symbolByAssetId, command.PeriodStart, command.PeriodEnd);

        return Result<CalculateAccountingResponse>.Success(
            new CalculateAccountingResponse(
                engineResult.Run.Id,
                engineResult.Run.PolicyVersion,
                engineResult.Run.CalculatedAt,
                engineResult.Run.DisposalCount,
                engineResult.SkippedOwnTransferCount,
                engineResult.IncompleteDisposalCount,
                engineResult.Run.TotalRealizedResultBrl,
                byAsset,
                engineResult.Warnings.Take(50).ToList()));
    }

    private static IReadOnlyList<AssetGainLossSummaryResponse> BuildAssetSummaries(
        IReadOnlyList<RealizedGainLoss> gainLosses,
        IReadOnlyDictionary<Guid, string> symbolByAssetId,
        DateTimeOffset? periodStart,
        DateTimeOffset? periodEnd)
    {
        IEnumerable<RealizedGainLoss> query = gainLosses;
        if (periodStart is not null)
        {
            query = query.Where(item => item.EffectiveAt >= periodStart);
        }

        if (periodEnd is not null)
        {
            query = query.Where(item => item.EffectiveAt <= periodEnd);
        }

        return query
            .GroupBy(item => item.AssetId)
            .Select(group =>
            {
                var proceeds = group.Sum(item => item.ProceedsBrl ?? 0m);
                var cost = group.Sum(item => item.CostAllocatedBrl);
                return new AssetGainLossSummaryResponse(
                    group.Key,
                    symbolByAssetId.TryGetValue(group.Key, out var symbol) ? symbol : "desconhecido",
                    group.Count(),
                    proceeds,
                    cost,
                    group.Sum(item => item.RealizedResultBrl));
            })
            .OrderByDescending(item => Math.Abs(item.NetRealizedResultBrl))
            .ToList();
    }
}

public sealed class GetLatestAccountingSummaryHandler(
    IAccountingRepository accounting,
    IAssetRepository assets)
{
    public async Task<Result<CalculateAccountingResponse>> HandleAsync(
        GetLatestAccountingSummaryQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var run = await accounting.GetLatestRunAsync(query.OwnerId, cancellationToken);
        if (run is null)
        {
            return Result<CalculateAccountingResponse>.Failure(
                "AccountingNotCalculated",
                "Nenhum cálculo contábil encontrado para este titular.");
        }

        var gainLosses = await accounting.ListGainLossesByRunAsync(run.Id, cancellationToken);
        var assetList = await assets.ListAsync(cancellationToken);
        var symbolByAssetId = assetList.ToDictionary(asset => asset.Id, asset => asset.Symbol);

        var byAsset = gainLosses
            .GroupBy(item => item.AssetId)
            .Select(group => new AssetGainLossSummaryResponse(
                group.Key,
                symbolByAssetId.TryGetValue(group.Key, out var symbol) ? symbol : "desconhecido",
                group.Count(),
                group.Sum(item => item.ProceedsBrl ?? 0m),
                group.Sum(item => item.CostAllocatedBrl),
                group.Sum(item => item.RealizedResultBrl)))
            .OrderByDescending(item => Math.Abs(item.NetRealizedResultBrl))
            .ToList();

        return Result<CalculateAccountingResponse>.Success(
            new CalculateAccountingResponse(
                run.Id,
                run.PolicyVersion,
                run.CalculatedAt,
                run.DisposalCount,
                SkippedOwnTransferCount: 0,
                IncompleteDisposalCount: run.Status == DisposalCalculationStatus.Complete ? 0 : 1,
                run.TotalRealizedResultBrl,
                byAsset,
                Warnings: []));
    }
}