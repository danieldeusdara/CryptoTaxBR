namespace CryptoTaxBR.Application.Abstractions.MarketData;

public interface IMarketPriceProvider
{
    /// <summary>
    /// Spot prices in BRL. Missing entries mean the asset was not requested or has no market mapping.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, AssetSpotPriceBrl>> GetSpotPricesBrlAsync(
        IReadOnlyList<AssetMarketPriceRequest> requests,
        CancellationToken cancellationToken = default);
}

public sealed record AssetMarketPriceRequest(
    Guid AssetId,
    string Symbol,
    string CanonicalKey,
    string? CoinGeckoId);

public sealed record AssetSpotPriceBrl(
    decimal? PriceBrl,
    bool IsAvailable,
    DateTimeOffset? RetrievedAt);