namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// Helius Enhanced Transactions API (mainnet). API key from https://dashboard.helius.dev — explorer credential only, never a wallet key.
/// Docs: https://www.helius.dev/docs/api-reference/enhanced-transactions/overview
/// </summary>
public sealed class HeliusOptions
{
    public const string SectionName = "Blockchain:Helius";

    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Default Helius mainnet host for Enhanced Transactions.</summary>
    public string BaseUrl { get; set; } = "https://mainnet.helius-rpc.com";

    /// <summary>Placeholder for <see cref="Application.Abstractions.Blockchain.IBlockchainExplorerClient.ChainId"/>; Solana mainnet has no EVM chain id.</summary>
    public long ChainId { get; set; }

    public int PageSize { get; set; } = 100;

    public int MaxPages { get; set; } = 5;
}