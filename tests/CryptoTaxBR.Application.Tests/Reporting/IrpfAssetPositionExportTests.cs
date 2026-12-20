using CryptoTaxBR.Application.Features.Reporting;

namespace CryptoTaxBR.Application.Tests.Reporting;

public sealed class IrpfAssetPositionExportTests
{
    private static readonly Guid AssetId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public void Irpf_export_uses_expected_file_name_and_position_fields()
    {
        var referenceDate = new DateOnly(2025, 12, 31);
        var generatedAt = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);
        var lines = new List<IrpfAssetPositionLineResponse>
        {
            new(
                AssetId,
                WalletId: null,
                AssetSymbol: "BTC",
                GoodCode: 81,
                GoodCodeLabel: "Criptoativo (Bitcoin)",
                Discrimination: "Bitcoin (BTC)",
                CountryLocation: "Brasil",
                IsSelfCustodian: true,
                Quantity: 0.5m,
                AverageAcquisitionCostBrl: 100_000m,
                TotalAcquisitionValueBrl: 50_000m),
        };

        var export = IrpfAssetPositionExport.ToJsonFile(
            year: 2025,
            referenceDate,
            generatedAt,
            totalAcquisitionValueBrl: 50_000m,
            lines,
            warnings: ["Exemplo de aviso"]);

        Assert.Equal("irpf-posicao-bens-2025.json", export.FileName);
        Assert.Equal("application/json", export.ContentType);
        Assert.Contains("\"documentKind\": \"IRPF_ASSET_POSITION\"", export.Content, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"referenceDate\": \"2025-12-31\"", export.Content);
        Assert.Contains("\"assetSymbol\": \"BTC\"", export.Content);
        Assert.Contains("\"goodCode\": 81", export.Content);
        Assert.Contains("\"totalAcquisitionValueBrl\": 50000", export.Content);
        Assert.Contains("\"warnings\"", export.Content);
    }
}