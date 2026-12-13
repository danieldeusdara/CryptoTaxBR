namespace CryptoTaxBR.Infrastructure.Blockchain;

public sealed record EtherscanNativeAsset(string Identifier, string Symbol, string Name)
{
    public static EtherscanNativeAsset FromOptions(EtherscanChainOptionsBase options) =>
        new(
            options.NativeAssetIdentifier.Trim().ToLowerInvariant(),
            options.NativeSymbol.Trim(),
            options.NativeName.Trim());
}