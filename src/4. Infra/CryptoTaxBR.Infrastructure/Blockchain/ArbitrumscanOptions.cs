using CryptoTaxBR.Application.Features.Blockchain;

namespace CryptoTaxBR.Infrastructure.Blockchain;

public sealed class ArbitrumscanOptions : EtherscanChainOptionsBase
{
    public const string SectionName = "Blockchain:Arbitrum";

    public ArbitrumscanOptions()
    {
        NetworkKey = BlockchainNetworks.ArbitrumMainnet;
        ChainId = 42161;
        NativeAssetIdentifier = "eth";
        NativeSymbol = "ETH";
        NativeName = "Ether";
        ExplorerName = "Arbiscan";
    }
}