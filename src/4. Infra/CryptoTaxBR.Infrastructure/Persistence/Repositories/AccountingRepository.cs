using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Accounting;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.Infrastructure.Persistence.Repositories;

public sealed class AccountingRepository(AppDbContext dbContext) : IAccountingRepository
{
    public async Task DeleteByOwnerAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var runs = await dbContext.AccountingCalculationRuns
            .Where(run => run.OwnerId == ownerId)
            .Select(run => run.Id)
            .ToListAsync(cancellationToken);

        if (runs.Count == 0)
        {
            return;
        }

        var disposalIds = await dbContext.Disposals
            .Where(disposal => runs.Contains(disposal.CalculationRunId))
            .Select(disposal => disposal.Id)
            .ToListAsync(cancellationToken);

        await dbContext.RealizedGainLosses
            .Where(item => runs.Contains(item.CalculationRunId))
            .ExecuteDeleteAsync(cancellationToken);

        if (disposalIds.Count > 0)
        {
            await dbContext.LotAllocations
                .Where(allocation => disposalIds.Contains(allocation.DisposalId))
                .ExecuteDeleteAsync(cancellationToken);
        }

        await dbContext.Disposals
            .Where(disposal => runs.Contains(disposal.CalculationRunId))
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.AcquisitionLots
            .Where(lot => runs.Contains(lot.CalculationRunId))
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.AccountingCalculationRuns
            .Where(run => run.OwnerId == ownerId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task AddCalculationAsync(
        AccountingCalculationRun run,
        IEnumerable<AcquisitionLot> lots,
        IEnumerable<Disposal> disposals,
        IEnumerable<LotAllocation> allocations,
        IEnumerable<RealizedGainLoss> gainLosses,
        CancellationToken cancellationToken)
    {
        await dbContext.AccountingCalculationRuns.AddAsync(run, cancellationToken);
        await dbContext.AcquisitionLots.AddRangeAsync(lots, cancellationToken);
        await dbContext.Disposals.AddRangeAsync(disposals, cancellationToken);
        await dbContext.LotAllocations.AddRangeAsync(allocations, cancellationToken);
        await dbContext.RealizedGainLosses.AddRangeAsync(gainLosses, cancellationToken);
    }

    public async Task<AccountingCalculationRun?> GetLatestRunAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await dbContext.AccountingCalculationRuns
            .AsNoTracking()
            .Where(run => run.OwnerId == ownerId)
            .OrderByDescending(run => run.CalculatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<RealizedGainLoss>> ListGainLossesByRunAsync(
        Guid calculationRunId,
        CancellationToken cancellationToken) =>
        await dbContext.RealizedGainLosses
            .AsNoTracking()
            .Where(item => item.CalculationRunId == calculationRunId)
            .OrderBy(item => item.EffectiveAt)
            .ToListAsync(cancellationToken);
}