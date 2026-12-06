using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.Infrastructure.Persistence.Repositories;

public sealed class TransactionRepository(AppDbContext dbContext) : ITransactionRepository
{
    public Task<bool> ExistsByImportBatchAsync(Guid importBatchId, CancellationToken cancellationToken) =>
        dbContext.Transactions.AnyAsync(transaction => transaction.ImportBatchId == importBatchId, cancellationToken);

    public Task AddRangeAsync(IEnumerable<Transaction> transactions, CancellationToken cancellationToken) =>
        dbContext.Transactions.AddRangeAsync(transactions, cancellationToken);
}