using CryptoTaxBR.Application.Features.Blockchain;

namespace CryptoTaxBR.Infrastructure.Blockchain;

public class EtherscanChainOptionsBase
{
    public string ApiKey { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = "https://api.etherscan.io/v2/api";

    public long ChainId { get; set; }

    public int PageSize { get; set; } = 100;

    public int MaxPages { get; set; } = 5;

    public string NetworkKey { get; set; } = string.Empty;

    public string NativeAssetIdentifier { get; set; } = string.Empty;

    public string NativeSymbol { get; set; } = string.Empty;

    public string NativeName { get; set; } = string.Empty;

    /// <summary>Label used in user-facing error messages (Etherscan, Polygonscan, Arbiscan).</summary>
    public string ExplorerName { get; set; } = "Etherscan";
}