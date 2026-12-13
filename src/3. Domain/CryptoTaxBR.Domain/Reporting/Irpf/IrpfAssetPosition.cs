using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Reporting.Irpf;

/// <summary>
/// Linha de posição para a ficha Bens e Direitos do IRPF (referência em 31/12).
/// Não representa o arquivo oficial da Receita Federal.
/// </summary>
public sealed class IrpfAssetPosition
{
    private IrpfAssetPosition(
        Guid assetId,
        Guid? walletId,
        IrpfAssetGoodCode goodCode,
        string discrimination,
        string countryLocation,
        bool isSelfCustodian,
        decimal quantityOnReferenceDate,
        decimal averageAcquisitionCostBrl,
        decimal totalAcquisitionValueBrl,
        DateOnly referenceDate)
    {
        AssetId = assetId;
        WalletId = walletId;
        GoodCode = goodCode;
        Discrimination = discrimination;
        CountryLocation = countryLocation;
        IsSelfCustodian = isSelfCustodian;
        QuantityOnReferenceDate = quantityOnReferenceDate;
        AverageAcquisitionCostBrl = averageAcquisitionCostBrl;
        TotalAcquisitionValueBrl = totalAcquisitionValueBrl;
        ReferenceDate = referenceDate;
    }

    public Guid AssetId { get; }

    public Guid? WalletId { get; }

    public IrpfAssetGoodCode GoodCode { get; }

    public string Discrimination { get; }

    public string CountryLocation { get; }

    public bool IsSelfCustodian { get; }

    public decimal QuantityOnReferenceDate { get; }

    public decimal AverageAcquisitionCostBrl { get; }

    public decimal TotalAcquisitionValueBrl { get; }

    public DateOnly ReferenceDate { get; }

    public static IrpfAssetPosition Create(
        Asset asset,
        Guid? walletId,
        string walletLabel,
        string countryLocation,
        bool isSelfCustodian,
        decimal quantityOnReferenceDate,
        decimal averageAcquisitionCostBrl,
        DateOnly referenceDate)
    {
        ArgumentNullException.ThrowIfNull(asset);

        if (quantityOnReferenceDate <= 0m)
        {
            throw new DomainException(
                "IrpfPositionQuantityInvalid",
                "A quantidade na data de referência deve ser maior que zero.");
        }

        if (averageAcquisitionCostBrl < 0m)
        {
            throw new DomainException(
                "IrpfPositionCostInvalid",
                "O custo médio de aquisição não pode ser negativo.");
        }

        var totalValue = quantityOnReferenceDate * averageAcquisitionCostBrl;
        var goodCode = IrpfAssetGoodCodeRules.Resolve(asset);
        var discrimination = IrpfAssetPositionDiscrimination.Build(
            asset.Symbol,
            walletLabel,
            quantityOnReferenceDate,
            averageAcquisitionCostBrl);

        return new IrpfAssetPosition(
            asset.Id,
            walletId,
            goodCode,
            discrimination,
            Guard.Required(countryLocation, "CountryRequired", "País de localização é obrigatório."),
            isSelfCustodian,
            quantityOnReferenceDate,
            averageAcquisitionCostBrl,
            totalValue,
            referenceDate);
    }
}