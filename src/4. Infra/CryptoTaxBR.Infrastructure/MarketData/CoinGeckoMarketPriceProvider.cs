using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CryptoTaxBR.Application.Abstractions.MarketData;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CryptoTaxBR.Infrastructure.MarketData;

public sealed class CoinGeckoMarketPriceProvider(
    HttpClient httpClient,
    IMemoryCache cache,
    IOptions<CoinGeckoOptions> options,
    TimeProvider timeProvider,
    ILogger<CoinGeckoMarketPriceProvider> logger) : IMarketPriceProvider
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(20);

    public async Task<IReadOnlyDictionary<Guid, AssetSpotPriceBrl>> GetSpotPricesBrlAsync(
        IReadOnlyList<AssetMarketPriceRequest> requests,
        CancellationToken cancellationToken = default)
    {
        if (requests.Count == 0)
        {
            return new Dictionary<Guid, AssetSpotPriceBrl>();
        }

        var settings = options.Value;
        var cacheDuration = TimeSpan.FromMinutes(Math.Clamp(settings.CacheMinutes, 1, 60));
        var now = timeProvider.GetUtcNow();
        var result = new Dictionary<Guid, AssetSpotPriceBrl>();
        var idsToFetch = new HashSet<string>(StringComparer.Ordinal);

        foreach (var request in requests)
        {
            if (string.IsNullOrWhiteSpace(request.CoinGeckoId))
            {
                result[request.AssetId] = Unavailable(now);
                continue;
            }

            var cacheKey = CacheKey(request.CoinGeckoId);
            if (cache.TryGetValue(cacheKey, out CachedSpotPrice? cached) && cached is not null)
            {
                result[request.AssetId] = new AssetSpotPriceBrl(cached.PriceBrl, cached.IsAvailable, cached.RetrievedAt);
                continue;
            }

            idsToFetch.Add(request.CoinGeckoId);
        }

        if (idsToFetch.Count > 0)
        {
            var fetched = await FetchPricesAsync(idsToFetch, settings, cancellationToken);
            foreach (var coinGeckoId in idsToFetch)
            {
                fetched.TryGetValue(coinGeckoId, out var quote);
                var spot = quote ?? Unavailable(now);
                cache.Set(
                    CacheKey(coinGeckoId),
                    new CachedSpotPrice(spot.PriceBrl, spot.IsAvailable, spot.RetrievedAt ?? now),
                    cacheDuration);
            }

            foreach (var request in requests)
            {
                if (result.ContainsKey(request.AssetId) || string.IsNullOrWhiteSpace(request.CoinGeckoId))
                {
                    continue;
                }

                if (cache.TryGetValue(CacheKey(request.CoinGeckoId), out CachedSpotPrice? cached) && cached is not null)
                {
                    result[request.AssetId] = new AssetSpotPriceBrl(cached.PriceBrl, cached.IsAvailable, cached.RetrievedAt);
                }
                else
                {
                    result[request.AssetId] = Unavailable(now);
                }
            }
        }

        return result;
    }

    private async Task<IReadOnlyDictionary<string, AssetSpotPriceBrl>> FetchPricesAsync(
        IReadOnlyCollection<string> coinGeckoIds,
        CoinGeckoOptions settings,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var result = new Dictionary<string, AssetSpotPriceBrl>(StringComparer.Ordinal);

        foreach (var chunk in coinGeckoIds.Chunk(100))
        {
            var ids = string.Join(',', chunk);
            var path =
                $"api/v3/simple/price?ids={Uri.EscapeDataString(ids)}&vs_currencies=brl&precision=full";

            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(RequestTimeout);

                using var requestMessage = new HttpRequestMessage(HttpMethod.Get, path);
                if (!string.IsNullOrWhiteSpace(settings.ApiKey))
                {
                    requestMessage.Headers.TryAddWithoutValidation("x-cg-pro-api-key", settings.ApiKey);
                }

                using var response = await httpClient.SendAsync(requestMessage, cts.Token);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning(
                        "CoinGecko price request failed with status {StatusCode} for ids {Ids}",
                        (int)response.StatusCode,
                        ids);
                    foreach (var id in chunk)
                    {
                        result[id] = Unavailable(now);
                    }

                    continue;
                }

                var payload = await response.Content.ReadFromJsonAsync<Dictionary<string, CoinGeckoPriceNode>>(
                    cancellationToken: cts.Token);

                foreach (var id in chunk)
                {
                    if (payload is not null
                        && payload.TryGetValue(id, out var node)
                        && node.Brl is { } brlElement
                        && TryParsePrice(brlElement, out var priceBrl))
                    {
                        result[id] = new AssetSpotPriceBrl(priceBrl, true, now);
                    }
                    else
                    {
                        result[id] = Unavailable(now);
                    }
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("CoinGecko price request timed out for ids {Ids}", ids);
                foreach (var id in chunk)
                {
                    result[id] = Unavailable(now);
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or NotSupportedException or InvalidOperationException)
            {
                logger.LogWarning(ex, "CoinGecko price request error for ids {Ids}", ids);
                foreach (var id in chunk)
                {
                    result[id] = Unavailable(now);
                }
            }
        }

        return result;
    }

    private static bool TryParsePrice(JsonElement brlElement, out decimal priceBrl)
    {
        priceBrl = 0m;
        switch (brlElement.ValueKind)
        {
            case JsonValueKind.Number:
                return brlElement.TryGetDecimal(out priceBrl) && priceBrl > 0m;
            case JsonValueKind.String:
                return decimal.TryParse(
                           brlElement.GetString(),
                           NumberStyles.Number,
                           CultureInfo.InvariantCulture,
                           out priceBrl)
                       && priceBrl > 0m;
            default:
                return false;
        }
    }

    private static AssetSpotPriceBrl Unavailable(DateTimeOffset at) =>
        new(null, false, at);

    private static string CacheKey(string coinGeckoId) => $"coingecko:brl:{coinGeckoId}";

    private sealed record CachedSpotPrice(decimal? PriceBrl, bool IsAvailable, DateTimeOffset RetrievedAt);

    private sealed class CoinGeckoPriceNode
    {
        [JsonPropertyName("brl")]
        public JsonElement? Brl { get; init; }
    }
}