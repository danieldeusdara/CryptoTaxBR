using CryptoTaxBR.Domain.Imports;

namespace CryptoTaxBR.Application.Abstractions.Persistence;

public interface IImportBatchRepository
{
    Task<ImportBatch?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<ImportBatch?> GetByIdForOwnerAsync(Guid id, Guid ownerId, CancellationToken cancellationToken);

    Task AddAsync(ImportBatch batch, CancellationToken cancellationToken);

    Task UpdateAsync(ImportBatch batch, CancellationToken cancellationToken);
}