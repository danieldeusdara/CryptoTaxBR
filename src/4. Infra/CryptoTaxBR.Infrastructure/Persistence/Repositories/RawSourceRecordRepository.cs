using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Imports;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.Infrastructure.Persistence.Repositories;

public sealed class RawSourceRecordRepository(AppDbContext dbContext) : IRawSourceRecordRepository
{
    public async Task<IReadOnlyList<RawSourceRecord>> ListByBatchAsync(
        Guid importBatchId,
        CancellationToken cancellationToken)
    {
        var items = await dbContext.RawSourceRecords
            .AsNoTracking()
            .Where(record => record.ImportBatchId == importBatchId)
            .OrderBy(record => record.RowNumber)
            .ToListAsync(cancellationToken);

        return items;
    }

    public async Task<IReadOnlyList<RawSourceRecord>> ListByBatchForUpdateAsync(
        Guid importBatchId,
        CancellationToken cancellationToken)
    {
        var items = await dbContext.RawSourceRecords
            .Where(record => record.ImportBatchId == importBatchId)
            .OrderBy(record => record.RowNumber)
            .ToListAsync(cancellationToken);

        return items;
    }

    public Task AddRangeAsync(IEnumerable<RawSourceRecord> records, CancellationToken cancellationToken) =>
        dbContext.RawSourceRecords.AddRangeAsync(records, cancellationToken);

    public Task UpdateRangeAsync(IEnumerable<RawSourceRecord> records, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task<bool> ExistsCommittedSourceRecordAsync(
        Guid ownerId,
        string sourceKey,
        string sourceRecordId,
        CancellationToken cancellationToken) =>
        (
            from record in dbContext.RawSourceRecords
            join batch in dbContext.ImportBatches on record.ImportBatchId equals batch.Id
            where batch.OwnerId == ownerId
                && batch.SourceKey == sourceKey
                && batch.Status == ImportBatchStatus.Committed
                && record.SourceRecordId == sourceRecordId
                && record.ProcessingStatus == RawSourceProcessingStatus.Committed
            select record.Id).AnyAsync(cancellationToken);
}