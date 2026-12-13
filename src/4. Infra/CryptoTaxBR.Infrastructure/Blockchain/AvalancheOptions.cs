using CryptoTaxBR.Application.Features.Blockchain;

namespace CryptoTaxBR.Infrastructure.Blockchain;

public sealed class AvalancheOptions : EtherscanChainOptionsBase
{
    public const string SectionName = "Blockchain:Avalanche";

    public AvalancheOptions()
    {
        NetworkKey = BlockchainNetworks.AvalancheMainnet;
        ChainId = 43114;
        NativeAssetIdentifier = "avax";
        NativeSymbol = "AVAX";
        NativeName = "Avalanche";
        ExplorerName = "Snowtrace";
    }
}