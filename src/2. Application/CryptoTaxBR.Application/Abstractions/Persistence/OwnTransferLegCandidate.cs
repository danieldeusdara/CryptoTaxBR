using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Abstractions.Persistence;

public sealed record OwnTransferLegCandidate(
    Guid LegId,
    Guid TransactionId,
    Guid AssetId,
    decimal Quantity,
    DateTimeOffset OccurredAt,
    TransactionType TransactionType,
    LegDirection Direction,
    Guid? NetworkId = null,
    Guid? WalletId = null,
    string? TransactionHash = null);