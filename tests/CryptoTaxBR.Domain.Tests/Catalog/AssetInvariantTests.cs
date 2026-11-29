using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Domain.Tests.Catalog;

public sealed class AssetInvariantTests
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 11, 29, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CanonicalKey_rejects_blank_value()
    {
        var exception = Assert.Throws<DomainException>(() => CanonicalKey.FromPersisted(" "));

        Assert.Equal("CanonicalKeyRequired", exception.Code);
    }

    [Fact]
    public void Native_identity_uses_network_and_identifier_not_symbol()
    {
        var ethereum = NetworkFixture.Ethereum();
        var asset = Asset.CreateNative(
            Guid.NewGuid(),
            ethereum,
            nativeAssetIdentifier: "ether",
            name: "Ether",
            symbol: "ETH",
            decimals: 18,
            metadataSource: "manual",
            CreatedAt);

        Assert.Equal("native:ethereum-mainnet:ether", asset.CanonicalKey.Value);
        Assert.Equal("ETH", asset.Symbol);
        Assert.Equal(ethereum.Id, asset.NetworkId);
        Assert.Null(asset.ContractAddress);
        Assert.Null(asset.MintAddress);
    }

    [Fact]
    public void Assets_with_the_same_symbol_keep_distinct_canonical_keys()
    {
        var onChain = Asset.CreateNative(
            Guid.NewGuid(),
            NetworkFixture.Ethereum(),
            "eth",
            "Ether",
            "ETH",
            18,
            "manual",
            CreatedAt);
        var exchange = Asset.CreateExchangeAsset(
            Guid.NewGuid(),
            "binance",
            "ETH",
            "Ether",
            "ETH",
            18,
            "binance",
            CreatedAt);

        Assert.Equal(onChain.Symbol, exchange.Symbol);
        Assert.NotEqual(onChain.CanonicalKey, exchange.CanonicalKey);
        Assert.Null(exchange.NetworkId);
    }

    [Fact]
    public void Renaming_symbol_does_not_change_canonical_key()
    {
        var asset = Asset.CreateNative(
            Guid.NewGuid(),
            NetworkFixture.Ethereum(),
            "eth",
            "Ether",
            "ETH",
            18,
            "manual",
            CreatedAt);
        var key = asset.CanonicalKey;

        asset.UpdateDetails("Ether", "WETH", 18, "manual", true, CreatedAt.AddMinutes(1));

        Assert.Equal(key, asset.CanonicalKey);
        Assert.Equal("WETH", asset.Symbol);
    }

    [Fact]
    public void Unknown_decimals_stay_null()
    {
        var asset = Asset.CreateNative(
            Guid.NewGuid(),
            NetworkFixture.Ethereum(),
            "eth",
            "Ether",
            "ETH",
            decimals: null,
            metadataSource: "manual",
            CreatedAt);

        Assert.Null(asset.Decimals);

        asset.UpdateDetails("Ether", "ETH", null, "manual", true, CreatedAt.AddMinutes(1));

        Assert.Null(asset.Decimals);
    }

    [Fact]
    public void Zero_decimals_are_preserved()
    {
        var asset = Asset.CreateToken(
            Guid.NewGuid(),
            NetworkFixture.Ethereum(),
            contractAddress: "0xABC",
            mintAddress: null,
            name: "Vote",
            symbol: "VOTE",
            decimals: 0,
            metadataSource: "manual",
            CreatedAt);

        Assert.Equal(0, asset.Decimals);
        Assert.Equal("0xabc", asset.ContractAddress!.Value);
        Assert.StartsWith("token:ethereum-mainnet:0xabc", asset.CanonicalKey.Value, StringComparison.Ordinal);
    }

    [Fact]
    public void Negative_decimals_are_rejected()
    {
        var exception = Assert.Throws<DomainException>(() => Asset.CreateNative(
            Guid.NewGuid(),
            NetworkFixture.Ethereum(),
            "eth",
            "Ether",
            "ETH",
            decimals: -1,
            metadataSource: "manual",
            CreatedAt));

        Assert.Equal("DecimalsInvalid", exception.Code);
    }

    [Fact]
    public void Token_requires_exactly_one_on_chain_address()
    {
        var missing = Assert.Throws<DomainException>(() => Asset.CreateToken(
            Guid.NewGuid(),
            NetworkFixture.Ethereum(),
            null,
            null,
            "Token",
            "TKN",
            18,
            "manual",
            CreatedAt));
        var both = Assert.Throws<DomainException>(() => Asset.CreateToken(
            Guid.NewGuid(),
            NetworkFixture.Ethereum(),
            "0xabc",
            "mint",
            "Token",
            "TKN",
            18,
            "manual",
            CreatedAt));

        Assert.Equal("TokenAddressRequired", missing.Code);
        Assert.Equal("TokenAddressAmbiguous", both.Code);
    }

    [Fact]
    public void Solana_token_preserves_mint_address_case()
    {
        const string mint = "So11111111111111111111111111111111111111112";
        var asset = Asset.CreateToken(
            Guid.NewGuid(),
            NetworkFixture.Solana(),
            contractAddress: null,
            mintAddress: mint,
            name: "Wrapped SOL",
            symbol: "SOL",
            decimals: 9,
            metadataSource: "manual",
            CreatedAt);

        Assert.Equal(mint, asset.MintAddress!.Value);
        Assert.Null(asset.ContractAddress);
        Assert.Equal($"token:solana-mainnet:{mint}", asset.CanonicalKey.Value);
    }

    [Fact]
    public void Fiat_identity_uses_currency_code_not_symbol()
    {
        var asset = Asset.CreateFiat(
            Guid.NewGuid(),
            "brl",
            "Real",
            "R$",
            decimals: null,
            metadataSource: "manual",
            CreatedAt);

        Assert.Equal("fiat:BRL", asset.CanonicalKey.Value);
        Assert.Equal("R$", asset.Symbol);
        Assert.Null(asset.NetworkId);
        Assert.Equal(AssetType.Fiat, asset.AssetType);
    }

    [Fact]
    public void Exchange_asset_requires_provider_identity()
    {
        var exception = Assert.Throws<DomainException>(() => Asset.CreateExchangeAsset(
            Guid.NewGuid(),
            " ",
            "BTC",
            "Bitcoin",
            "BTC",
            8,
            "manual",
            CreatedAt));

        Assert.Equal("ProviderNamespaceRequired", exception.Code);
    }
}
