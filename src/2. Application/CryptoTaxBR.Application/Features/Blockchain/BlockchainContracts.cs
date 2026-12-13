using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Blockchain;

public static class BlockchainNetworks
{
    public const string EthereumMainnet = "ethereum-mainnet";

    public const string SolanaMainnet = "solana-mainnet";

    public const string BitcoinMainnet = "bitcoin-mainnet";

    public const string PolygonMainnet = "polygon-mainnet";

    public const string ArbitrumMainnet = "arbitrum-mainnet";

    public const string AvalancheMainnet = "avalanche-mainnet";

    public const string NearMainnet = "near-mainnet";

    public static bool UsesCaseSensitiveAddresses(string networkKey) =>
        string.Equals(networkKey, SolanaMainnet, StringComparison.Ordinal)
        || string.Equals(networkKey, BitcoinMainnet, StringComparison.Ordinal)
        || string.Equals(networkKey, NearMainnet, StringComparison.Ordinal);
}

public static class BlockchainSourceKeys
{
    public const string EtherscanEthereumMainnet = "etherscan-ethereum-mainnet";

    public const string HeliusSolanaMainnet = "helius-solana-mainnet";

    public const string BlockstreamBitcoinMainnet = "blockstream-bitcoin-mainnet";

    public const string EtherscanPolygonMainnet = "etherscan-polygon-mainnet";

    public const string EtherscanArbitrumMainnet = "etherscan-arbitrum-mainnet";

    public const string EtherscanAvalancheMainnet = "etherscan-avalanche-mainnet";

    public const string NearBlocksNearMainnet = "nearblocks-near-mainnet";

    public static string ForNetworkKey(string networkKey) =>
        networkKey switch
        {
            BlockchainNetworks.EthereumMainnet => EtherscanEthereumMainnet,
            BlockchainNetworks.PolygonMainnet => EtherscanPolygonMainnet,
            BlockchainNetworks.ArbitrumMainnet => EtherscanArbitrumMainnet,
            BlockchainNetworks.AvalancheMainnet => EtherscanAvalancheMainnet,
            BlockchainNetworks.SolanaMainnet => HeliusSolanaMainnet,
            BlockchainNetworks.BitcoinMainnet => BlockstreamBitcoinMainnet,
            BlockchainNetworks.NearMainnet => NearBlocksNearMainnet,
            _ => throw new InvalidOperationException($"Não há chave de origem de explorer para a rede {networkKey}."),
        };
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
