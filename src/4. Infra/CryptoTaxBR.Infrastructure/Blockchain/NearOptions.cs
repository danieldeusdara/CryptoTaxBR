namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// NearBlocks REST API (NEAR mainnet). Optional API key from https://nearblocks.io/apis — explorer credential only, never a wallet key.
/// Docs: https://api.nearblocks.io/api-docs/
/// </summary>
public sealed class NearOptions
{
    public const string SectionName = "Blockchain:Near";

    public string ApiKey { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = "https://api.nearblocks.io";

    /// <summary>Placeholder for <see cref="Application.Abstractions.Blockchain.IBlockchainExplorerClient.ChainId"/>; NEAR mainnet has no EVM chain id.</summary>
    public long ChainId { get; set; }

    public int PageSize { get; set; } = 25;

    public int MaxPages { get; set; } = 5;
}