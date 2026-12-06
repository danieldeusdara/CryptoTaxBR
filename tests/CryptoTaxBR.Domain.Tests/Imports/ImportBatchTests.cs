using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Imports;

namespace CryptoTaxBR.Domain.Tests.Imports;

public sealed class ImportBatchTests
{
    private static readonly Guid OwnerId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public void MarkPreview_requires_parsing_status()
    {
        var batch = CreateBatch();
        var exception = Assert.Throws<DomainException>(() =>
            batch.MarkPreview(1, 0, 0, null));

        Assert.Equal("ImportBatchStatusInvalid", exception.Code);
    }

    [Fact]
    public void Lifecycle_reaches_committed_from_preview()
    {
        var batch = CreateBatch();
        var started = DateTimeOffset.UtcNow;

        batch.MarkParsing(started);
        batch.MarkPreview(rowCount: 2, errorCount: 1, warningCount: 0, summaryJson: "{}");
        batch.MarkCommitted(started.AddMinutes(1), importedCount: 1, duplicateCount: 0, errorCount: 1);

        Assert.Equal(ImportBatchStatus.Committed, batch.Status);
        Assert.Equal(1, batch.ImportedCount);
    }

    private static ImportBatch CreateBatch() =>
        ImportBatch.Create(
            Guid.NewGuid(),
            OwnerId,
            ImportSourceType.ExchangeCsv,
            "binance-spot-trades",
            "1.0.0",
            accountId: null,
            "trades.csv",
            "abc123",
            DateTimeOffset.UtcNow);
}