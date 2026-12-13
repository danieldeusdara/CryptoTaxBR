namespace CryptoTaxBR.Application.Features.Reconciliation;

public sealed record ReconcileOwnTransfersCommand(
    Guid OwnerId,
    decimal QuantityTolerancePercent = 0.5m,
    int TimeWindowHours = 48);

public sealed record ReconcileOwnTransfersResponse(
    int MatchesCreated,
    int OutgoingLegsConsidered,
    int IncomingLegsConsidered,
    int UnmatchedOutgoingLegs,
    int UnmatchedIncomingLegs);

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