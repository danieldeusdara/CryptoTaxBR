namespace CryptoTaxBR.Infrastructure.MarketData;

public sealed class CoinGeckoOptions
{
    public const string SectionName = "MarketData:CoinGecko";

    public string BaseUrl { get; set; } = "https://api.coingecko.com/";

    /// <summary>Optional pro/demo API key (header x-cg-pro-api-key).</summary>
    public string? ApiKey { get; set; }

    public int CacheMinutes { get; set; } = 8;
}