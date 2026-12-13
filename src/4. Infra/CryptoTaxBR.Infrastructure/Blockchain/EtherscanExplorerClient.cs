using Microsoft.Extensions.Options;

namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// Public Etherscan read for Ethereum mainnet.
/// </summary>
public sealed class EtherscanExplorerClient(HttpClient httpClient, IOptions<EtherscanOptions> options)
    : EtherscanCompatibleExplorerClient(httpClient, Options.Create(ChainOptions(options)))
{
    private static EtherscanChainOptionsBase ChainOptions(IOptions<EtherscanOptions> options) => options.Value;
}