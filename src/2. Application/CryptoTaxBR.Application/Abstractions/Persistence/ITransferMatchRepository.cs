using CryptoTaxBR.Domain.Reconciliation;

namespace CryptoTaxBR.Application.Abstractions.Persistence;

public interface ITransferMatchRepository
{
    Task<IReadOnlyList<TransferMatch>> ListAcceptedByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<TransferMatch>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<TransferMatch>> ListPendingReviewByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<TransferMatch?> GetByIdForOwnerForUpdateAsync(
        Guid ownerId,
        Guid matchId,
        CancellationToken cancellationToken);

    Task AddRangeAsync(IEnumerable<TransferMatch> matches, CancellationToken cancellationToken);
}