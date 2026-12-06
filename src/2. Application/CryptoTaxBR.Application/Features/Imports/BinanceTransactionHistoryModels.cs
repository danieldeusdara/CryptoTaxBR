using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Imports;

public sealed record BinanceTransactionHistoryLine(
    Guid RawSourceRecordId,
    string? SourceRecordId,
    DateTimeOffset OccurredAtUtc,
    string Account,
    string Operation,
    string Coin,
    decimal Change,
    string? Remark);

public sealed record NormalizedLegDraft(
    Guid RawSourceRecordId,
    string CoinSymbol,
    LegDirection Direction,
    decimal Quantity,
    string? Notes);

public sealed record NormalizedTransactionDraft(
    TransactionType TransactionType,
    TransactionStatus Status,
    string? SourceRecordId,
    string ExternalId,
    string? Description,
    IReadOnlyList<NormalizedLegDraft> Legs,
    IReadOnlyList<Guid> RawSourceRecordIds);