using Microsoft.Extensions.Options;

namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// Public Polygonscan-compatible read for Polygon PoS mainnet.
/// </summary>
public sealed class PolygonExplorerClient(HttpClient httpClient, IOptions<PolygonscanOptions> options)
    : EtherscanCompatibleExplorerClient(httpClient, Options.Create(ChainOptions(options)))
{
    private static EtherscanChainOptionsBase ChainOptions(IOptions<PolygonscanOptions> options) => options.Value;
}