using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Abstractions.Persistence;

public interface ITransactionRepository
{
    Task<bool> ExistsByImportBatchAsync(Guid importBatchId, CancellationToken cancellationToken);

    Task AddRangeAsync(IEnumerable<Transaction> transactions, CancellationToken cancellationToken);
}