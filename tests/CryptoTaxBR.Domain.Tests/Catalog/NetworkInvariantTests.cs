using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Domain.Tests.Catalog;

public sealed class NetworkInvariantTests
{
    [Fact]
    public void NetworkKey_is_normalized_to_a_slug()
    {
        var key = NetworkKey.Create(" Ethereum-Mainnet ");

        Assert.Equal("ethereum-mainnet", key.Value);
    }

    [Fact]
    public void NetworkKey_rejects_blank_and_invalid_shapes()
    {
        var blank = Assert.Throws<DomainException>(() => NetworkKey.Create(" "));
        var invalid = Assert.Throws<DomainException>(() => NetworkKey.Create("ethereum_mainnet"));

        Assert.Equal("NetworkKeyRequired", blank.Code);
        Assert.Equal("NetworkKeyInvalid", invalid.Code);
    }

    [Fact]
    public void Chain_id_must_be_positive_when_present()
    {
        var exception = Assert.Throws<DomainException>(() => Network.Create(
            Guid.NewGuid(),
            "Ethereum",
            NetworkKey.Create("ethereum-mainnet"),
            NetworkFamily.Evm,
            chainId: 0,
            explorerBaseUrl: null));

        Assert.Equal("ChainIdInvalid", exception.Code);
    }

    [Fact]
    public void Explorer_url_must_be_absolute_http_or_https()
    {
        var exception = Assert.Throws<DomainException>(() => Network.Create(
            Guid.NewGuid(),
            "Ethereum",
            NetworkKey.Create("ethereum-mainnet"),
            NetworkFamily.Evm,
            1,
            "etherscan.io"));

        Assert.Equal("ExplorerUrlInvalid", exception.Code);
    }

    [Fact]
    public void Update_does_not_replace_network_key()
    {
        var network = NetworkFixture.Ethereum();
        var key = network.NetworkKey;

        network.Update("Ethereum Mainnet", 1, "https://etherscan.io", isActive: false);

        Assert.Equal(key, network.NetworkKey);
        Assert.False(network.IsActive);
        Assert.Equal("Ethereum Mainnet", network.Name);
    }
}
