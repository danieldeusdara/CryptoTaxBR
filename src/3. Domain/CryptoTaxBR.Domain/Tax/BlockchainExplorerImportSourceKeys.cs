namespace CryptoTaxBR.Domain.Tax;

/// <summary>
/// Chaves de lote de importação originadas de sincronização com explorers públicos (autocustódia).
/// </summary>
public static class BlockchainExplorerImportSourceKeys
{
    public const string EtherscanEthereumMainnet = "etherscan-ethereum-mainnet";

    public const string HeliusSolanaMainnet = "helius-solana-mainnet";

    public const string BlockstreamBitcoinMainnet = "blockstream-bitcoin-mainnet";

    public const string EtherscanPolygonMainnet = "etherscan-polygon-mainnet";

    public const string EtherscanArbitrumMainnet = "etherscan-arbitrum-mainnet";

    public const string EtherscanAvalancheMainnet = "etherscan-avalanche-mainnet";

    public const string NearBlocksNearMainnet = "nearblocks-near-mainnet";

    public static IReadOnlySet<string> DefaultExplorerKeys { get; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            EtherscanEthereumMainnet,
            HeliusSolanaMainnet,
            BlockstreamBitcoinMainnet,
            EtherscanPolygonMainnet,
            EtherscanArbitrumMainnet,
            EtherscanAvalancheMainnet,
            NearBlocksNearMainnet,
        };

    public static bool IsExplorerSourceKey(string? sourceKey) =>
        sourceKey is not null && DefaultExplorerKeys.Contains(sourceKey);
}