namespace CryptoTaxBR.Application.Features.Transactions;

public sealed record UpdateTransactionLegValueBrlCommand(
    Guid OwnerId,
    Guid TransactionId,
    Guid LegId,
    decimal ValueBrl);

public sealed record UpdateTransactionLegValueBrlResponse(Guid LegId, decimal ValueBrl);

public sealed record ListIncompleteDisposalValuationsQuery(Guid OwnerId);

public sealed record IncompleteDisposalValuationLegResponse(
    Guid LegId,
    string AssetSymbol,
    string Direction,
    decimal Quantity,
    decimal? ValueBrl);

public sealed record IncompleteDisposalValuationResponse(
    Guid TransactionId,
    DateTimeOffset OccurredAt,
    string TransactionType,
    string? Description,
    IReadOnlyList<IncompleteDisposalValuationLegResponse> LegsNeedingValue);