using CryptoTaxBR.Application.Features.Blockchain;

namespace CryptoTaxBR.Infrastructure.Blockchain;

public sealed class EtherscanOptions : EtherscanChainOptionsBase
{
    public const string SectionName = "Blockchain:Etherscan";

    public EtherscanOptions()
    {
        NetworkKey = BlockchainNetworks.EthereumMainnet;
        ChainId = 1;
        NativeAssetIdentifier = "eth";
        NativeSymbol = "ETH";
        NativeName = "Ether";
        ExplorerName = "Etherscan";
    }
}
