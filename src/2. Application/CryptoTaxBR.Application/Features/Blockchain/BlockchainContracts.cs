using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Blockchain;

public static class BlockchainNetworks
{
    public const string EthereumMainnet = "ethereum-mainnet";
}

public static class BlockchainSourceKeys
{
    public const string EtherscanEthereumMainnet = "etherscan-ethereum-mainnet";
}

public sealed record SyncWalletTransactionsCommand(Guid OwnerId, Guid WalletId);

public sealed record SyncWalletTransactionsResponse(
    Guid? ImportBatchId,
    int AddressesSynced,
    int AddressesSkipped,
    int TransactionsCreated,
    int Duplicates,
    int NeedsReview,
    int Ignored,
    bool HasMore,
    IReadOnlyList<string> Messages);

public sealed record ChainNormalizationResult(
    string SourceFingerprint,
    IReadOnlyList<ChainTransactionDraft> Drafts);

public sealed record ChainTransactionDraft(
    string ExternalId,
    string TransactionHash,
    int? EventIndex,
    TransactionType TransactionType,
    TransactionStatus Status,
    DateTimeOffset OccurredAt,
    string Description,
    ChainLegDraft? Leg);

public sealed record ChainLegDraft(
    string? NativeAssetIdentifier,
    string? TokenContract,
    string Symbol,
    string Name,
    int? Decimals,
    LegDirection Direction,
    decimal Quantity,
    string? Notes);
