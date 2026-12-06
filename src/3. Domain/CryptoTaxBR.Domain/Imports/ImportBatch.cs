using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Imports;

public sealed class ImportBatch : Entity
{
    private ImportBatch()
    {
    }

    private ImportBatch(
        Guid id,
        Guid ownerId,
        ImportSourceType sourceType,
        string sourceKey,
        string parserVersion,
        Guid? accountId,
        string? originalFileName,
        string? fileHash,
        DateTimeOffset createdAt)
        : base(id)
    {
        OwnerId = ownerId;
        SourceType = sourceType;
        SourceKey = sourceKey;
        ParserVersion = parserVersion;
        AccountId = accountId;
        OriginalFileName = originalFileName;
        FileHash = fileHash;
        Status = ImportBatchStatus.Created;
        CreatedAt = createdAt;
    }

    public Guid OwnerId { get; private set; }

    public ImportSourceType SourceType { get; private set; }

    public string SourceKey { get; private set; } = null!;

    public Guid? AccountId { get; private set; }

    public string? OriginalFileName { get; private set; }

    public string? FileHash { get; private set; }

    public string ParserVersion { get; private set; } = null!;

    public ImportBatchStatus Status { get; private set; }

    public DateTimeOffset? StartedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public int RowCount { get; private set; }

    public int ImportedCount { get; private set; }

    public int DuplicateCount { get; private set; }

    public int ErrorCount { get; private set; }

    public int WarningCount { get; private set; }

    public string? SummaryJson { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static ImportBatch Create(
        Guid id,
        Guid ownerId,
        ImportSourceType sourceType,
        string sourceKey,
        string parserVersion,
        Guid? accountId,
        string? originalFileName,
        string? fileHash,
        DateTimeOffset createdAt)
    {
        if (!Enum.IsDefined(sourceType))
        {
            throw new DomainException("ImportSourceTypeInvalid", "Import source type is invalid.");
        }

        return new ImportBatch(
            id,
            Guard.Required(ownerId, "OwnerIdRequired", "Owner id is required."),
            sourceType,
            Guard.Required(sourceKey, "SourceKeyRequired", "Source key is required."),
            Guard.Required(parserVersion, "ParserVersionRequired", "Parser version is required."),
            accountId,
            Guard.Optional(originalFileName),
            Guard.Optional(fileHash),
            Guard.Required(createdAt, "TimestampRequired", "Timestamp is required."));
    }

    public void MarkParsing(DateTimeOffset startedAt)
    {
        if (Status is not ImportBatchStatus.Created)
        {
            throw new DomainException(
                "ImportBatchStatusInvalid",
                "Import batch can only start parsing from created status.");
        }

        Status = ImportBatchStatus.Parsing;
        StartedAt = Guard.Required(startedAt, "TimestampRequired", "Start timestamp is required.");
    }

    public void MarkPreview(
        int rowCount,
        int errorCount,
        int warningCount,
        string? summaryJson)
    {
        if (Status is not ImportBatchStatus.Parsing)
        {
            throw new DomainException(
                "ImportBatchStatusInvalid",
                "Import batch can only enter preview while parsing.");
        }

        if (rowCount < 0 || errorCount < 0 || warningCount < 0)
        {
            throw new DomainException("ImportCountsInvalid", "Import counts cannot be negative.");
        }

        Status = ImportBatchStatus.Preview;
        RowCount = rowCount;
        ErrorCount = errorCount;
        WarningCount = warningCount;
        SummaryJson = Guard.Optional(summaryJson);
    }

    public void MarkCommitted(
        DateTimeOffset completedAt,
        int importedCount,
        int duplicateCount,
        int errorCount)
    {
        if (Status is not ImportBatchStatus.Preview)
        {
            throw new DomainException(
                "ImportBatchStatusInvalid",
                "Import batch can only be committed from preview status.");
        }

        if (importedCount < 0 || duplicateCount < 0 || errorCount < 0)
        {
            throw new DomainException("ImportCountsInvalid", "Import counts cannot be negative.");
        }

        Status = ImportBatchStatus.Committed;
        CompletedAt = Guard.Required(completedAt, "TimestampRequired", "Completion timestamp is required.");
        ImportedCount = importedCount;
        DuplicateCount = duplicateCount;
        ErrorCount = errorCount;
    }

    public void MarkFailed()
    {
        if (Status is ImportBatchStatus.Committed)
        {
            throw new DomainException(
                "ImportBatchStatusInvalid",
                "A committed import batch cannot be marked failed.");
        }

        Status = ImportBatchStatus.Failed;
    }
}