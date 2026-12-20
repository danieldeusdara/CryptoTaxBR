namespace CryptoTaxBR.Application.Features.Reporting;

public static class IrpfAssetPositionExport
{
    private const string Disclaimer =
        "Conteúdo estruturado para apoio à preparação fiscal. Não é layout oficial da Receita Federal.";

    public static FiscalDocumentFileExport ToJsonFile(
        int year,
        DateOnly referenceDate,
        DateTimeOffset generatedAt,
        decimal totalAcquisitionValueBrl,
        IReadOnlyList<IrpfAssetPositionLineResponse> positions,
        IReadOnlyList<string> warnings) =>
        new(
            BuildFileName(year),
            "application/json",
            ReportingJsonSerialization.Serialize(new IrpfAssetPositionsJsonExport(
                DocumentKind: "IRPF_ASSET_POSITION",
                year,
                referenceDate,
                generatedAt,
                totalAcquisitionValueBrl,
                positions.Select(ToLineExport).ToList(),
                warnings,
                Disclaimer)));

    public static string BuildFileName(int year) =>
        $"irpf-posicao-bens-{year}.json";

    private static IrpfAssetPositionLineJsonExport ToLineExport(IrpfAssetPositionLineResponse line) =>
        new(
            line.AssetId,
            line.WalletId,
            line.AssetSymbol,
            line.GoodCode,
            line.GoodCodeLabel,
            line.Discrimination,
            line.CountryLocation,
            line.IsSelfCustodian,
            line.Quantity,
            line.AverageAcquisitionCostBrl,
            line.TotalAcquisitionValueBrl);
}

internal sealed record IrpfAssetPositionsJsonExport(
    string DocumentKind,
    int Year,
    DateOnly ReferenceDate,
    DateTimeOffset GeneratedAt,
    decimal TotalAcquisitionValueBrl,
    IReadOnlyList<IrpfAssetPositionLineJsonExport> Positions,
    IReadOnlyList<string> Warnings,
    string Disclaimer);

internal sealed record IrpfAssetPositionLineJsonExport(
    Guid AssetId,
    Guid? WalletId,
    string AssetSymbol,
    int GoodCode,
    string GoodCodeLabel,
    string Discrimination,
    string CountryLocation,
    bool IsSelfCustodian,
    decimal Quantity,
    decimal AverageAcquisitionCostBrl,
    decimal TotalAcquisitionValueBrl);