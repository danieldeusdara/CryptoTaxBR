using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Networks;
using CryptoTaxBR.Domain.Wallets;
using CryptoTaxBR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.IntegrationTests.Persistence;

public sealed class CatalogModelTests
{
    [Fact]
    public void Catalog_model_uses_unique_indexes_for_stable_identity()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=cryptotaxbr;Username=cryptotaxbr;Password=changeme")
            .Options;

        using var context = new AppDbContext(options);
        var model = context.Model;

        var networkKey = model.FindEntityType(typeof(Network))!
            .GetIndexes()
            .Single(index => index.Properties.Any(property => property.Name == nameof(Network.NetworkKey)));
        Assert.True(networkKey.IsUnique);

        var assetEntity = model.FindEntityType(typeof(Asset))!;
        var canonicalKey = assetEntity.GetIndexes()
            .Single(index => index.Properties.Any(property => property.Name == nameof(Asset.CanonicalKey)));
        Assert.True(canonicalKey.IsUnique);
        Assert.DoesNotContain(
            assetEntity.GetIndexes(),
            index => index.IsUnique
                && index.Properties.Count == 1
                && index.Properties[0].Name == nameof(Asset.Symbol));

        var addressIndex = model.FindEntityType(typeof(WalletAddress))!
            .GetIndexes()
            .Single(index =>
                index.Properties.Count == 2
                && index.Properties.Any(property => property.Name == nameof(WalletAddress.NetworkId))
                && index.Properties.Any(property => property.Name == nameof(WalletAddress.Address)));
        Assert.True(addressIndex.IsUnique);

        var ethereum = NetworkKey.Create("ethereum-mainnet");
        Assert.Contains(
            "NetworkKey",
            context.Networks.Where(network => network.NetworkKey == ethereum).ToQueryString(),
            StringComparison.Ordinal);

        var brl = CanonicalKey.ForFiat("BRL");
        Assert.Contains(
            "CanonicalKey",
            context.Assets.Where(asset => asset.CanonicalKey == brl).ToQueryString(),
            StringComparison.Ordinal);

        var address = PublicAddress.FromPersisted("0xabc");
        Assert.Contains(
            "Address",
            context.WalletAddresses
                .Where(item => item.NetworkId == Guid.Empty && item.Address == address)
                .ToQueryString(),
            StringComparison.Ordinal);
    }
}
