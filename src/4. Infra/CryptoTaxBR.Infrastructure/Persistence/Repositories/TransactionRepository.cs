using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Reconciliation;
using CryptoTaxBR.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.Infrastructure.Persistence.Repositories;

public sealed class TransactionRepository(AppDbContext dbContext) : ITransactionRepository
{
    public Task<bool> ExistsByImportBatchAsync(Guid importBatchId, CancellationToken cancellationToken) =>
        dbContext.Transactions.AnyAsync(transaction => transaction.ImportBatchId == importBatchId, cancellationToken);

    public Task AddRangeAsync(IEnumerable<Transaction> transactions, CancellationToken cancellationToken) =>
        dbContext.Transactions.AddRangeAsync(transactions, cancellationToken);

    public async Task<IReadOnlyList<OwnTransferLegCandidate>> ListOwnTransferLegCandidatesAsync(
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        var matchedTransactionIds = dbContext.TransferMatches
            .Where(match => match.OwnerId == ownerId && match.Status == TransferMatchStatus.Accepted)
            .SelectMany(match => new[] { match.OutgoingTransactionId, match.IncomingTransactionId });

        var ownTransferClassification = TransactionClassifications.OwnTransfer;

        var query =
            from leg in dbContext.TransactionLegs
            join transaction in dbContext.Transactions on leg.TransactionId equals transaction.Id
            where transaction.OwnerId == ownerId
                  && transaction.Status != TransactionStatus.Rejected
                  && (transaction.TaxClassification == null
                      || transaction.TaxClassification != ownTransferClassification)
                  && (transaction.AccountingClassification == null
                      || transaction.AccountingClassification != ownTransferClassification)
                  && (transaction.TransactionType == TransactionType.Deposit
                      || transaction.TransactionType == TransactionType.Withdrawal)
                  && !matchedTransactionIds.Contains(transaction.Id)
            select new OwnTransferLegCandidate(
                leg.Id,
                transaction.Id,
                leg.AssetId,
                leg.Quantity,
                transaction.OccurredAt,
                transaction.TransactionType,
                leg.Direction,
                transaction.NetworkId,
                transaction.AccountId,
                transaction.TransactionHash);

        return await query.AsNoTracking().ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Transaction>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await dbContext.Transactions
            .AsNoTracking()
            .Include(transaction => transaction.Legs)
            .Where(transaction => transaction.OwnerId == ownerId)
            .OrderByDescending(transaction => transaction.OccurredAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Transaction>> GetByIdsAsync(
        Guid ownerId,
        IReadOnlyCollection<Guid> transactionIds,
        CancellationToken cancellationToken)
    {
        if (transactionIds.Count == 0)
        {
            return [];
        }

        return await dbContext.Transactions
            .Include(transaction => transaction.Legs)
            .Where(transaction => transaction.OwnerId == ownerId && transactionIds.Contains(transaction.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<Transaction?> GetByIdForOwnerForUpdateAsync(
        Guid ownerId,
        Guid transactionId,
        CancellationToken cancellationToken) =>
        dbContext.Transactions
            .Include(transaction => transaction.Legs)
            .FirstOrDefaultAsync(
                transaction => transaction.OwnerId == ownerId && transaction.Id == transactionId,
                cancellationToken);

    public Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        dbContext.Transactions.Update(transaction);
        return Task.CompletedTask;
    }
}