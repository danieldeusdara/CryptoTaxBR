using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Assets;

namespace CryptoTaxBR.Application.Features.Imports;

internal sealed class ImportAssetResolver(IAssetRepository assets, TimeProvider timeProvider)
{
    private const string BinanceProvider = "binance";
    private const string ImportMetadataSource = "import:binance";

    private static readonly HashSet<string> FiatCodes =
        new(StringComparer.OrdinalIgnoreCase) { "BRL", "USD", "EUR" };

    private readonly Dictionary<string, Asset> _resolvedByCanonicalKey = new(StringComparer.Ordinal);

    public async Task<Asset> ResolveCoinAsync(string coinSymbol, CancellationToken cancellationToken)
    {
        var symbol = coinSymbol.Trim().ToUpperInvariant();
        var canonicalKey = IsFiat(symbol)
            ? CanonicalKey.ForFiat(symbol)
            : CanonicalKey.ForExchangeAsset(BinanceProvider, symbol);

        if (_resolvedByCanonicalKey.TryGetValue(canonicalKey.Value, out var cached))
        {
            return cached;
        }

        var existing = await assets.GetByCanonicalKeyAsync(canonicalKey, cancellationToken);
        if (existing is not null)
        {
            _resolvedByCanonicalKey[canonicalKey.Value] = existing;
            return existing;
        }

        var now = timeProvider.GetUtcNow();
        Asset asset = IsFiat(symbol)
            ? Asset.CreateFiat(Guid.NewGuid(), symbol, symbol, symbol, decimals: 2, ImportMetadataSource, now)
            : Asset.CreateExchangeAsset(
                Guid.NewGuid(),
                BinanceProvider,
                symbol,
                name: symbol,
                symbol,
                decimals: null,
                ImportMetadataSource,
                now);

        await assets.AddAsync(asset, cancellationToken);
        _resolvedByCanonicalKey[canonicalKey.Value] = asset;
        return asset;
    }

    private static bool IsFiat(string symbol) => FiatCodes.Contains(symbol);
}