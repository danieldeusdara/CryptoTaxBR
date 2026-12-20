using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Reconciliation;

public sealed class TransferMatch : Entity
{
    private TransferMatch()
    {
    }

    private TransferMatch(
        Guid id,
        Guid ownerId,
        Guid outgoingTransactionId,
        Guid incomingTransactionId,
        TransferMatchStatus status,
        TransferMatchMethod matchMethod,
        decimal? confidenceScore,
        string? evidenceJson,
        DateTimeOffset? matchedAt,
        DateTimeOffset? reviewedAt,
        string? reviewerNotes)
        : base(id)
    {
        OwnerId = ownerId;
        OutgoingTransactionId = outgoingTransactionId;
        IncomingTransactionId = incomingTransactionId;
        Status = status;
        MatchMethod = matchMethod;
        ConfidenceScore = confidenceScore;
        EvidenceJson = evidenceJson;
        MatchedAt = matchedAt;
        ReviewedAt = reviewedAt;
        ReviewerNotes = reviewerNotes;
    }

    public Guid OwnerId { get; private set; }

    public Guid OutgoingTransactionId { get; private set; }

    public Guid IncomingTransactionId { get; private set; }

    public TransferMatchStatus Status { get; private set; }

    public TransferMatchMethod MatchMethod { get; private set; }

    public decimal? ConfidenceScore { get; private set; }

    public string? EvidenceJson { get; private set; }

    public DateTimeOffset? MatchedAt { get; private set; }

    public DateTimeOffset? ReviewedAt { get; private set; }

    public string? ReviewerNotes { get; private set; }

    public static TransferMatch CreateSuggested(
        Guid id,
        Guid ownerId,
        Guid outgoingTransactionId,
        Guid incomingTransactionId,
        TransferMatchMethod matchMethod,
        decimal? confidenceScore,
        string? evidenceJson)
    {
        ValidateTransactionPair(ownerId, outgoingTransactionId, incomingTransactionId);
        ValidateMatchMethod(matchMethod);

        if (confidenceScore is < 0m or > 1m)
        {
            throw new DomainException("ConfidenceScoreInvalid", "Confidence score must be between 0 and 1.");
        }

        return new TransferMatch(
            id,
            Guard.Required(ownerId, "OwnerIdRequired", "Owner id is required."),
            outgoingTransactionId,
            incomingTransactionId,
            TransferMatchStatus.Suggested,
            matchMethod,
            confidenceScore,
            Guard.Optional(evidenceJson),
            matchedAt: null,
            reviewedAt: null,
            reviewerNotes: null);
    }

    public static TransferMatch CreateForReview(
        Guid id,
        Guid ownerId,
        Guid outgoingTransactionId,
        Guid incomingTransactionId,
        TransferMatchMethod matchMethod,
        decimal? confidenceScore,
        string? evidenceJson,
        decimal reviewThreshold = 0.75m)
    {
        ValidateTransactionPair(ownerId, outgoingTransactionId, incomingTransactionId);
        ValidateMatchMethod(matchMethod);

        if (confidenceScore is < 0m or > 1m)
        {
            throw new DomainException("ConfidenceScoreInvalid", "Confidence score must be between 0 and 1.");
        }

        var status = confidenceScore is null || confidenceScore < reviewThreshold
            ? TransferMatchStatus.NeedsReview
            : TransferMatchStatus.Suggested;

        return new TransferMatch(
            id,
            Guard.Required(ownerId, "OwnerIdRequired", "Owner id is required."),
            outgoingTransactionId,
            incomingTransactionId,
            status,
            matchMethod,
            confidenceScore,
            Guard.Optional(evidenceJson),
            matchedAt: null,
            reviewedAt: null,
            reviewerNotes: null);
    }

    public void Accept(DateTimeOffset reviewedAt, string? reviewerNotes = null)
    {
        if (Status is TransferMatchStatus.Rejected)
        {
            throw new DomainException("TransferMatchRejected", "A rejected match cannot be accepted.");
        }

        Status = TransferMatchStatus.Accepted;
        MatchedAt = reviewedAt;
        ReviewedAt = reviewedAt;
        ReviewerNotes = Guard.Optional(reviewerNotes);
    }

    public void Reject(DateTimeOffset reviewedAt, string? reviewerNotes = null)
    {
        if (Status is TransferMatchStatus.Accepted)
        {
            throw new DomainException("TransferMatchAccepted", "An accepted match cannot be rejected.");
        }

        Status = TransferMatchStatus.Rejected;
        ReviewedAt = reviewedAt;
        ReviewerNotes = Guard.Optional(reviewerNotes);
        MatchedAt = null;
    }

    private static void ValidateTransactionPair(Guid ownerId, Guid outgoingTransactionId, Guid incomingTransactionId)
    {
        Guard.Required(ownerId, "OwnerIdRequired", "Owner id is required.");

        if (outgoingTransactionId == Guid.Empty)
        {
            throw new DomainException("OutgoingTransactionIdRequired", "Outgoing transaction id is required.");
        }

        if (incomingTransactionId == Guid.Empty)
        {
            throw new DomainException("IncomingTransactionIdRequired", "Incoming transaction id is required.");
        }

        if (outgoingTransactionId == incomingTransactionId)
        {
            throw new DomainException(
                "TransferMatchSameTransaction",
                "Outgoing and incoming transactions must be different.");
        }
    }

    private static void ValidateMatchMethod(TransferMatchMethod matchMethod)
    {
        if (!Enum.IsDefined(matchMethod))
        {
            throw new DomainException("TransferMatchMethodInvalid", "Transfer match method is invalid.");
        }
    }
}