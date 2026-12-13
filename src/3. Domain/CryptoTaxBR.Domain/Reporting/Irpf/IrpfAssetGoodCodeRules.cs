using CryptoTaxBR.Domain.Assets;

namespace CryptoTaxBR.Domain.Reporting.Irpf;

public static class IrpfAssetGoodCodeRules
{
    public static IrpfAssetGoodCode Resolve(Asset asset)
    {
        ArgumentNullException.ThrowIfNull(asset);

        if (asset.AssetType is AssetType.Fiat)
        {
            throw new InvalidOperationException("Fiat assets are not reported in IRPF crypto goods.");
        }

        if (IsBitcoin(asset))
        {
            return IrpfAssetGoodCode.Bitcoin;
        }

        return IrpfAssetGoodCode.OtherCryptocurrencies;
    }

    public static string ToDisplayCode(IrpfAssetGoodCode code) => ((int)code).ToString();

    public static string ToPortugueseLabel(IrpfAssetGoodCode code) => code switch
    {
        IrpfAssetGoodCode.Bitcoin => "Bitcoin",
        IrpfAssetGoodCode.OtherCryptocurrencies => "Outras criptomoedas",
        _ => code.ToString(),
    };

    private static bool IsBitcoin(Asset asset)
    {
        if (string.Equals(asset.Symbol, "BTC", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var key = asset.CanonicalKey.Value;
        return key.Contains("bitcoin", StringComparison.OrdinalIgnoreCase)
               || key.Equals("btc", StringComparison.OrdinalIgnoreCase);
    }
}