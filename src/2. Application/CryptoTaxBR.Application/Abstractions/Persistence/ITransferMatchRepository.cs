using CryptoTaxBR.Domain.Reconciliation;

namespace CryptoTaxBR.Application.Abstractions.Persistence;

public interface ITransferMatchRepository
{
    Task<IReadOnlyList<TransferMatch>> ListAcceptedByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    Task AddRangeAsync(IEnumerable<TransferMatch> matches, CancellationToken cancellationToken);
}