using CryptoTaxBR.Application.Features.Blockchain;

namespace CryptoTaxBR.Infrastructure.Blockchain;

public sealed class PolygonscanOptions : EtherscanChainOptionsBase
{
    public const string SectionName = "Blockchain:Polygon";

    public PolygonscanOptions()
    {
        NetworkKey = BlockchainNetworks.PolygonMainnet;
        ChainId = 137;
        NativeAssetIdentifier = "pol";
        NativeSymbol = "POL";
        NativeName = "Polygon";
        ExplorerName = "Polygonscan";
    }
}