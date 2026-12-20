using CryptoTaxBR.Application.Features.Portfolio;

namespace CryptoTaxBR.Application.Tests.Portfolio;

public sealed class MarketPriceAssetMappingTests
{
    [Theory]
    [InlineData("BTC", "exchange:binance:BTC", "bitcoin")]
    [InlineData("ETH", "native:ethereum:eth", "ethereum")]
    [InlineData("SOL", "native:solana:sol", "solana")]
    [InlineData("USDT", "exchange:binance:USDT", "tether")]
    public void ResolveCoinGeckoId_maps_known_symbols_and_native_keys(string symbol, string canonicalKey, string expected)
    {
        var id = MarketPriceAssetMapping.ResolveCoinGeckoId(symbol, canonicalKey);

        Assert.Equal(expected, id);
    }

    [Fact]
    public void ResolveCoinGeckoId_returns_null_for_fiat()
    {
        var id = MarketPriceAssetMapping.ResolveCoinGeckoId("BRL", "fiat:brl");

        Assert.Null(id);
    }

    [Fact]
    public void ResolveCoinGeckoId_returns_null_for_unknown_token_without_mapping()
    {
        var id = MarketPriceAssetMapping.ResolveCoinGeckoId(
            "XYZTEST",
            "token:ethereum:0x0000000000000000000000000000000000000001");

        Assert.Null(id);
    }
}