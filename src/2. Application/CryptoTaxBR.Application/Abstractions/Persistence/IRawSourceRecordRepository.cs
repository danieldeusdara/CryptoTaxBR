using CryptoTaxBR.Domain.Imports;

namespace CryptoTaxBR.Application.Abstractions.Persistence;

public interface IRawSourceRecordRepository
{
    Task<IReadOnlyList<RawSourceRecord>> ListByBatchAsync(Guid importBatchId, CancellationToken cancellationToken);

    Task<IReadOnlyList<RawSourceRecord>> ListByBatchForUpdateAsync(
        Guid importBatchId,
        CancellationToken cancellationToken);

    Task AddRangeAsync(IEnumerable<RawSourceRecord> records, CancellationToken cancellationToken);

    Task UpdateRangeAsync(IEnumerable<RawSourceRecord> records, CancellationToken cancellationToken);

    Task<bool> ExistsCommittedSourceRecordAsync(
        Guid ownerId,
        string sourceKey,
        string sourceRecordId,
        CancellationToken cancellationToken);
}