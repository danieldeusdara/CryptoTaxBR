using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Imports;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.Infrastructure.Persistence.Repositories;

public sealed class ImportBatchRepository(AppDbContext dbContext) : IImportBatchRepository
{
    public Task<ImportBatch?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.ImportBatches.FirstOrDefaultAsync(batch => batch.Id == id, cancellationToken);

    public Task<ImportBatch?> GetByIdForOwnerAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        dbContext.ImportBatches.FirstOrDefaultAsync(
            batch => batch.Id == id && batch.OwnerId == ownerId,
            cancellationToken);

    public Task AddAsync(ImportBatch batch, CancellationToken cancellationToken) =>
        dbContext.ImportBatches.AddAsync(batch, cancellationToken).AsTask();

    public Task UpdateAsync(ImportBatch batch, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (dbContext.Entry(batch).State == EntityState.Detached)
        {
            dbContext.ImportBatches.Update(batch);
        }

        return Task.CompletedTask;
    }
}