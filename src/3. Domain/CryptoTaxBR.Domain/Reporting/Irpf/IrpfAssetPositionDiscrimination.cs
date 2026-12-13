using System.Globalization;

namespace CryptoTaxBR.Domain.Reporting.Irpf;

public static class IrpfAssetPositionDiscrimination
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static string Build(
        string assetSymbol,
        string walletLabel,
        decimal quantity,
        decimal averageAcquisitionCostBrl)
    {
        var symbol = string.IsNullOrWhiteSpace(assetSymbol) ? "ativo" : assetSymbol.Trim();
        var wallet = string.IsNullOrWhiteSpace(walletLabel) ? "consolidado" : walletLabel.Trim();
        var qty = quantity.ToString("G29", PtBr);
        var avg = averageAcquisitionCostBrl.ToString("N2", PtBr);

        return $"{symbol} — carteira {wallet} — quantidade {qty} — custo médio R$ {avg}";
    }
}