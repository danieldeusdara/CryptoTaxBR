namespace CryptoTaxBR.Application.Features.Reconciliation;

public sealed record ReconcileOwnTransfersCommand(
    Guid OwnerId,
    decimal QuantityTolerancePercent = 0.5m,
    int TimeWindowHours = 48);

public sealed record ReconcileOwnTransfersResponse(
    int SuggestionsCreated,
    int HighConfidenceSuggestedCount,
    int NeedsReviewCount,
    int OutgoingLegsConsidered,
    int IncomingLegsConsidered,
    int UnmatchedOutgoingLegs,
    int UnmatchedIncomingLegs);

public sealed record ListTransferMatchSuggestionsQuery(Guid OwnerId);

public sealed record TransferMatchLegSummaryResponse(
    Guid TransactionId,
    DateTimeOffset OccurredAt,
    string TransactionType,
    string? WalletName,
    string AssetSymbol,
    decimal Quantity,
    string? TransactionHash);

public sealed record TransferMatchSuggestionResponse(
    Guid MatchId,
    string Status,
    decimal? ConfidenceScore,
    string MatchMethod,
    TransferMatchLegSummaryResponse Outgoing,
    TransferMatchLegSummaryResponse Incoming,
    IReadOnlyList<string> EvidenceReasons);

public sealed record AcceptTransferMatchCommand(Guid OwnerId, Guid MatchId, string? ReviewerNotes);

public sealed record RejectTransferMatchCommand(Guid OwnerId, Guid MatchId, string? ReviewerNotes);

public sealed record ReviewTransferMatchResponse(Guid MatchId, string Status);

public sealed record ListTransactionsQuery(Guid OwnerId);

public sealed record TransactionLegResponse(
    Guid Id,
    Guid AssetId,
    string AssetSymbol,
    string Direction,
    decimal Quantity);

public sealed record TransactionSummaryResponse(
    Guid Id,
    DateTimeOffset OccurredAt,
    string TransactionType,
    string Status,
    string? TaxClassification,
    string? AccountingClassification,
    bool IsOwnTransfer,
    IReadOnlyList<TransactionLegResponse> Legs,
    string? Description,
    string? ImportOriginLabel,
    string? TaxCustodyScopeLabel,
    string? TaxCustodyScopeSource,
    string? TaxCustodyClassificationWarning);