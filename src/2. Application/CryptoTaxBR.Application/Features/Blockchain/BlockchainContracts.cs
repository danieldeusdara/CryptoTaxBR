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
    public const string EtherscanEthereumMainnet =
        CryptoTaxBR.Domain.Tax.BlockchainExplorerImportSourceKeys.EtherscanEthereumMainnet;

    public const string HeliusSolanaMainnet =
        CryptoTaxBR.Domain.Tax.BlockchainExplorerImportSourceKeys.HeliusSolanaMainnet;

    public const string BlockstreamBitcoinMainnet =
        CryptoTaxBR.Domain.Tax.BlockchainExplorerImportSourceKeys.BlockstreamBitcoinMainnet;

    public const string EtherscanPolygonMainnet =
        CryptoTaxBR.Domain.Tax.BlockchainExplorerImportSourceKeys.EtherscanPolygonMainnet;

    public const string EtherscanArbitrumMainnet =
        CryptoTaxBR.Domain.Tax.BlockchainExplorerImportSourceKeys.EtherscanArbitrumMainnet;

    public const string EtherscanAvalancheMainnet =
        CryptoTaxBR.Domain.Tax.BlockchainExplorerImportSourceKeys.EtherscanAvalancheMainnet;

    public const string NearBlocksNearMainnet =
        CryptoTaxBR.Domain.Tax.BlockchainExplorerImportSourceKeys.NearBlocksNearMainnet;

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
