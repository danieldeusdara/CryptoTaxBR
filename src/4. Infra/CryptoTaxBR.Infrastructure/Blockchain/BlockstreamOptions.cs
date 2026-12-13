namespace CryptoTaxBR.Infrastructure.Blockchain;

public sealed class BlockstreamOptions
{
    public const string SectionName = "Blockchain:Blockstream";

    /// <summary>Esplora-compatible API base URL (Blockstream or Mempool.space). No API key required.</summary>
    public string BaseUrl { get; set; } = "https://blockstream.info/api";

    /// <summary>Placeholder for <see cref="Application.Abstractions.Blockchain.IBlockchainExplorerClient.ChainId"/>; Bitcoin has no EVM chain id.</summary>
    public long ChainId { get; set; } = 0;

    /// <summary>Esplora returns at most 25 transactions per request; values above 25 are capped at runtime.</summary>
    public int PageSize { get; set; } = 25;

    public int MaxPages { get; set; } = 5;
}