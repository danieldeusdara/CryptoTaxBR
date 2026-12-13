using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Reporting.Irpf;
using CryptoTaxBR.Domain.Tests.Catalog;
using Xunit;

namespace CryptoTaxBR.Domain.Tests.Reporting;

public sealed class IrpfAssetGoodCodeRulesTests
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Resolve_BtcSymbol_ReturnsBitcoinCode()
    {
        var asset = CreateAsset("BTC", "bitcoin", NetworkFixture.Other());
        Assert.Equal(IrpfAssetGoodCode.Bitcoin, IrpfAssetGoodCodeRules.Resolve(asset));
        Assert.Equal("1", IrpfAssetGoodCodeRules.ToDisplayCode(IrpfAssetGoodCode.Bitcoin));
    }

    [Fact]
    public void Resolve_EthSymbol_ReturnsOtherCryptoCode()
    {
        var asset = CreateAsset("ETH", "ether", NetworkFixture.Ethereum());
        Assert.Equal(IrpfAssetGoodCode.OtherCryptocurrencies, IrpfAssetGoodCodeRules.Resolve(asset));
        Assert.Equal("2", IrpfAssetGoodCodeRules.ToDisplayCode(IrpfAssetGoodCode.OtherCryptocurrencies));
    }

    private static Asset CreateAsset(string symbol, string nativeId, Domain.Networks.Network network) =>
        Asset.CreateNative(
            Guid.NewGuid(),
            network,
            nativeAssetIdentifier: nativeId,
            name: symbol,
            symbol: symbol,
            decimals: 8,
            metadataSource: "test",
            CreatedAt);
}