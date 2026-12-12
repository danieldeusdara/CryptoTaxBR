using CryptoTaxBR.Domain.Accounting;

namespace CryptoTaxBR.Application.Abstractions.Persistence;

public interface IAccountingRepository
{
    Task DeleteByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    Task AddCalculationAsync(
        AccountingCalculationRun run,
        IEnumerable<AcquisitionLot> lots,
        IEnumerable<Disposal> disposals,
        IEnumerable<LotAllocation> allocations,
        IEnumerable<RealizedGainLoss> gainLosses,
        CancellationToken cancellationToken);

    Task<AccountingCalculationRun?> GetLatestRunAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<RealizedGainLoss>> ListGainLossesByRunAsync(
        Guid calculationRunId,
        CancellationToken cancellationToken);
}