using Microsoft.Extensions.Options;

namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// Public Snowtrace / Etherscan v2 read for Avalanche C-Chain mainnet.
/// </summary>
public sealed class AvalancheExplorerClient(HttpClient httpClient, IOptions<AvalancheOptions> options)
    : EtherscanCompatibleExplorerClient(httpClient, Options.Create(ChainOptions(options)))
{
    private static EtherscanChainOptionsBase ChainOptions(IOptions<AvalancheOptions> options) => options.Value;
}