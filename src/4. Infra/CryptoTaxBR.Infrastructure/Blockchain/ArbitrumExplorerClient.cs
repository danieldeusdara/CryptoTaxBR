using Microsoft.Extensions.Options;

namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// Public Arbiscan-compatible read for Arbitrum One mainnet.
/// </summary>
public sealed class ArbitrumExplorerClient(HttpClient httpClient, IOptions<ArbitrumscanOptions> options)
    : EtherscanCompatibleExplorerClient(httpClient, Options.Create(ChainOptions(options)))
{
    private static EtherscanChainOptionsBase ChainOptions(IOptions<ArbitrumscanOptions> options) => options.Value;
}