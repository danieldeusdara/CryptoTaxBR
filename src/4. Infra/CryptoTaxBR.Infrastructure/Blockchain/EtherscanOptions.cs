namespace CryptoTaxBR.Infrastructure.Blockchain;

public sealed class EtherscanOptions
{
    public const string SectionName = "Blockchain:Etherscan";

    public string ApiKey { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = "https://api.etherscan.io/v2/api";

    public long ChainId { get; set; } = 1;

    public int PageSize { get; set; } = 100;

    public int MaxPages { get; set; } = 5;
}
