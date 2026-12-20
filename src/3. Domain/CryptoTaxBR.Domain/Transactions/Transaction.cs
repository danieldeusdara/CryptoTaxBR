using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Transactions;

public sealed class Transaction : Entity
{
    private readonly List<TransactionLeg> _legs = [];

    private Transaction()
    {
    }

    private Transaction(
        Guid id,
        Guid ownerId,
        Guid? importBatchId,
        string? sourceRecordId,
        Guid? accountId,
        Guid? networkId,
        string? externalId,
        string? transactionHash,
        int? eventIndex,
        TransactionType transactionType,
        DateTimeOffset occurredAt,
        DateTimeOffset? sourceTimestamp,
        DateTimeOffset ingestedAt,
        TransactionStatus status,
        string? description,
        int version)
        : base(id)
    {
        OwnerId = ownerId;
        ImportBatchId = importBatchId;
        SourceRecordId = sourceRecordId;
        AccountId = accountId;
        NetworkId = networkId;
        ExternalId = externalId;
        TransactionHash = transactionHash;
        EventIndex = eventIndex;
        TransactionType = transactionType;
        OccurredAt = occurredAt;
        SourceTimestamp = sourceTimestamp;
        IngestedAt = ingestedAt;
        Status = status;
        Description = description;
        IsUserAdjusted = false;
        Version = version;
    }

    public Guid OwnerId { get; private set; }

    public Guid? ImportBatchId { get; private set; }

    public string? SourceRecordId { get; private set; }

    public Guid? AccountId { get; private set; }

    public Guid? NetworkId { get; private set; }

    public string? ExternalId { get; private set; }

    public string? TransactionHash { get; private set; }

    public int? EventIndex { get; private set; }

    public TransactionType TransactionType { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public DateTimeOffset? SourceTimestamp { get; private set; }

    public DateTimeOffset IngestedAt { get; private set; }

    public TransactionStatus Status { get; private set; }

    public string? AccountingClassification { get; private set; }

    public string? TaxClassification { get; private set; }

    public decimal? ClassificationConfidence { get; private set; }

    public string? Description { get; private set; }

    public string? UserNotes { get; private set; }

    public bool IsUserAdjusted { get; private set; }

    public int Version { get; private set; }

    public IReadOnlyCollection<TransactionLeg> Legs => _legs;

    public static Transaction CreateFromImport(
        Guid id,
        Guid ownerId,
        Guid importBatchId,
        string? sourceRecordId,
        string? externalId,
        TransactionType transactionType,
        DateTimeOffset occurredAt,
        DateTimeOffset ingestedAt,
        TransactionStatus status,
        string? description)
    {
        if (!Enum.IsDefined(transactionType))
        {
            throw new DomainException("TransactionTypeInvalid", "Transaction type is invalid.");
        }

        if (!Enum.IsDefined(status))
        {
            throw new DomainException("TransactionStatusInvalid", "Transaction status is invalid.");
        }

        return new Transaction(
            id,
            Guard.Required(ownerId, "OwnerIdRequired", "Owner id is required."),
            Guard.Required(importBatchId, "ImportBatchIdRequired", "Import batch id is required."),
            Guard.Optional(sourceRecordId),
            accountId: null,
            networkId: null,
            Guard.Optional(externalId),
            transactionHash: null,
            eventIndex: null,
            transactionType,
            Guard.Required(occurredAt, "OccurredAtRequired", "Occurred at is required."),
            sourceTimestamp: occurredAt,
            Guard.Required(ingestedAt, "IngestedAtRequired", "Ingested at is required."),
            status,
            Guard.Optional(description),
            version: 1);
    }

    public static Transaction CreateFromBlockchain(
        Guid id,
        Guid ownerId,
        Guid importBatchId,
        string sourceRecordId,
        Guid networkId,
        string externalId,
        string transactionHash,
        int? eventIndex,
        TransactionType transactionType,
        DateTimeOffset occurredAt,
        DateTimeOffset ingestedAt,
        TransactionStatus status,
        string? description,
        Guid? accountId = null)
    {
        if (!Enum.IsDefined(transactionType))
        {
            throw new DomainException("TransactionTypeInvalid", "Transaction type is invalid.");
        }

        if (!Enum.IsDefined(status))
        {
            throw new DomainException("TransactionStatusInvalid", "Transaction status is invalid.");
        }

        if (eventIndex is < 0)
        {
            throw new DomainException("EventIndexInvalid", "Event index cannot be negative.");
        }

        return new Transaction(
            id,
            Guard.Required(ownerId, "OwnerIdRequired", "Owner id is required."),
            Guard.Required(importBatchId, "ImportBatchIdRequired", "Import batch id is required."),
            Guard.Required(sourceRecordId, "SourceRecordIdRequired", "Source record id is required."),
            accountId,
            Guard.Required(networkId, "NetworkIdRequired", "Network id is required."),
            Guard.Required(externalId, "ExternalIdRequired", "External id is required."),
            Guard.Required(transactionHash, "TransactionHashRequired", "Transaction hash is required."),
            eventIndex,
            transactionType,
            Guard.Required(occurredAt, "OccurredAtRequired", "Occurred at is required."),
            sourceTimestamp: occurredAt,
            Guard.Required(ingestedAt, "IngestedAtRequired", "Ingested at is required."),
            status,
            Guard.Optional(description),
            version: 1);
    }

    public TransactionLeg AddLeg(
        Guid legId,
        Guid assetId,
        LegDirection direction,
        decimal quantity,
        decimal? valueBrl = null,
        ValuationStatus valuationStatus = ValuationStatus.Unknown,
        string? notes = null)
    {
        var leg = TransactionLeg.Create(legId, Id, assetId, direction, quantity, valueBrl, valuationStatus, notes);
        _legs.Add(leg);
        return leg;
    }

    public bool IsOwnTransfer =>
        string.Equals(TaxClassification, TransactionClassifications.OwnTransfer, StringComparison.Ordinal)
        || string.Equals(AccountingClassification, TransactionClassifications.OwnTransfer, StringComparison.Ordinal);

    public void MarkAsOwnTransferReconciled(decimal? confidenceScore)
    {
        if (Status is TransactionStatus.Rejected)
        {
            throw new DomainException("TransactionRejected", "A rejected transaction cannot be reconciled.");
        }

        Status = TransactionStatus.Reconciled;
        AccountingClassification = TransactionClassifications.OwnTransfer;
        TaxClassification = TransactionClassifications.OwnTransfer;
        ClassificationConfidence = confidenceScore;
    }

    public void ApplyManualLegValueBrl(Guid legId, decimal valueBrl)
    {
        var leg = _legs.FirstOrDefault(item => item.Id == legId);
        if (leg is null)
        {
            throw new DomainException("LegNotFound", "Transaction leg was not found.");
        }

        leg.SetManualValueBrl(valueBrl);
        IsUserAdjusted = true;
    }
}