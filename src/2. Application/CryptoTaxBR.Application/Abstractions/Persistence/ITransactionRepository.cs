using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Abstractions.Persistence;

public interface ITransactionRepository
{
    Task<bool> ExistsByImportBatchAsync(Guid importBatchId, CancellationToken cancellationToken);

    Task AddRangeAsync(IEnumerable<Transaction> transactions, CancellationToken cancellationToken);

    Task<IReadOnlyList<OwnTransferLegCandidate>> ListOwnTransferLegCandidatesAsync(
        Guid ownerId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Transaction>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Transaction>> GetByIdsAsync(
        Guid ownerId,
        IReadOnlyCollection<Guid> transactionIds,
        CancellationToken cancellationToken);

    Task<Transaction?> GetByIdForOwnerForUpdateAsync(
        Guid ownerId,
        Guid transactionId,
        CancellationToken cancellationToken);

    Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken);
}