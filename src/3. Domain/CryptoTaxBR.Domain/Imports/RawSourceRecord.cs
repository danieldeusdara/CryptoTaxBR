using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Imports;

public sealed class RawSourceRecord : Entity
{
    private RawSourceRecord()
    {
    }

    private RawSourceRecord(
        Guid id,
        Guid importBatchId,
        string? sourceRecordId,
        int? rowNumber,
        string payloadJson,
        string payloadHash,
        DateTimeOffset receivedAt,
        RawSourceProcessingStatus processingStatus,
        string? errorCode,
        string? errorMessage)
        : base(id)
    {
        ImportBatchId = importBatchId;
        SourceRecordId = sourceRecordId;
        RowNumber = rowNumber;
        PayloadJson = payloadJson;
        PayloadHash = payloadHash;
        ReceivedAt = receivedAt;
        ProcessingStatus = processingStatus;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
    }

    public Guid ImportBatchId { get; private set; }

    public string? SourceRecordId { get; private set; }

    public int? RowNumber { get; private set; }

    public string PayloadJson { get; private set; } = null!;

    public string PayloadHash { get; private set; } = null!;

    public DateTimeOffset ReceivedAt { get; private set; }

    public RawSourceProcessingStatus ProcessingStatus { get; private set; }

    public string? ErrorCode { get; private set; }

    public string? ErrorMessage { get; private set; }

    public static RawSourceRecord Create(
        Guid id,
        Guid importBatchId,
        string? sourceRecordId,
        int? rowNumber,
        string payloadJson,
        string payloadHash,
        DateTimeOffset receivedAt,
        RawSourceProcessingStatus processingStatus,
        string? errorCode,
        string? errorMessage)
    {
        if (!Enum.IsDefined(processingStatus))
        {
            throw new DomainException("ProcessingStatusInvalid", "Processing status is invalid.");
        }

        if (rowNumber is < 1)
        {
            throw new DomainException("RowNumberInvalid", "Row number must be positive when provided.");
        }

        return new RawSourceRecord(
            id,
            Guard.Required(importBatchId, "ImportBatchIdRequired", "Import batch id is required."),
            Guard.Optional(sourceRecordId),
            rowNumber,
            Guard.Required(payloadJson, "PayloadRequired", "Payload is required."),
            Guard.Required(payloadHash, "PayloadHashRequired", "Payload hash is required."),
            Guard.Required(receivedAt, "TimestampRequired", "Received timestamp is required."),
            processingStatus,
            Guard.Optional(errorCode),
            Guard.Optional(errorMessage));
    }

    public void MarkDuplicate(string? message)
    {
        ProcessingStatus = RawSourceProcessingStatus.Duplicate;
        ErrorCode = "DuplicateSourceRecord";
        ErrorMessage = Guard.Optional(message);
    }

    public void MarkCommitted()
    {
        if (ProcessingStatus is not (RawSourceProcessingStatus.Valid or RawSourceProcessingStatus.Pending))
        {
            throw new DomainException(
                "ProcessingStatusInvalid",
                "Only valid records can be committed.");
        }

        ProcessingStatus = RawSourceProcessingStatus.Committed;
    }
}