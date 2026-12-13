using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Application.Features.Blockchain;

internal sealed class ChainAssetResolver(IAssetRepository assets, TimeProvider timeProvider)
{
    private static string MetadataSource(Network network) =>
        network.NetworkKey.Value switch
        {
            BlockchainNetworks.EthereumMainnet => "explorer:etherscan",
            BlockchainNetworks.PolygonMainnet => "explorer:polygonscan",
            BlockchainNetworks.ArbitrumMainnet => "explorer:arbiscan",
            BlockchainNetworks.AvalancheMainnet => "explorer:snowtrace",
            BlockchainNetworks.SolanaMainnet => "explorer:helius",
            BlockchainNetworks.BitcoinMainnet => "explorer:blockstream",
            BlockchainNetworks.NearMainnet => "explorer:nearblocks",
            _ => "explorer:blockchain",
        };

    private readonly Dictionary<string, Asset> _cache = new(StringComparer.Ordinal);

    public async Task<Asset> ResolveAsync(
        Network network,
        ChainLegDraft leg,
        CancellationToken cancellationToken)
    {
        var canonical = leg.NativeAssetIdentifier is not null
            ? CanonicalKey.ForNative(network.NetworkKey, leg.NativeAssetIdentifier)
            : CanonicalKey.ForToken(
                network.NetworkKey,
                ContractAddress.Create(leg.TokenContract!, network.Family).Value);

        if (_cache.TryGetValue(canonical.Value, out var cached))
        {
            return cached;
        }

        var existing = await assets.GetByCanonicalKeyAsync(canonical, cancellationToken);
        if (existing is not null)
        {
            _cache[canonical.Value] = existing;
            return existing;
        }

        var now = timeProvider.GetUtcNow();
        var created = leg.NativeAssetIdentifier is not null
            ? Asset.CreateNative(
                Guid.NewGuid(),
                network,
                leg.NativeAssetIdentifier,
                leg.Name,
                leg.Symbol,
                leg.Decimals,
                MetadataSource(network),
                now)
            : Asset.CreateToken(
                Guid.NewGuid(),
                network,
                leg.TokenContract,
                mintAddress: null,
                leg.Name,
                leg.Symbol,
                leg.Decimals,
                MetadataSource(network),
                now);

        await assets.AddAsync(created, cancellationToken);
        _cache[canonical.Value] = created;
        return created;
    }
}
