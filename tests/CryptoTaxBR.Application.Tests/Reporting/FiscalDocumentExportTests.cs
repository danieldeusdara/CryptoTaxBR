using CryptoTaxBR.Application.Features.Reporting;
using CryptoTaxBR.Domain.Reporting.FiscalDocuments;

namespace CryptoTaxBR.Application.Tests.Reporting;

public sealed class FiscalDocumentExportTests
{
    private static readonly Guid OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void Gcap_export_uses_expected_file_name_and_json_kind()
    {
        var summary = CreateSummaryWithNationalTax(2026, 10);
        var document = GcapDocument.CreateFromSummary(summary, Guid.NewGuid(), DateTimeOffset.UtcNow);

        var export = FiscalDocumentExport.ToJsonFile(document);

        Assert.Equal("gcap-2026-10.json", export.FileName);
        Assert.Equal("application/json", export.ContentType);
        Assert.Contains("\"documentKind\": \"GCAP\"", export.Content, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"taxDueBrl\": 750", export.Content);
    }

    [Fact]
    public void Darf_export_includes_revenue_code_and_due_date()
    {
        var summary = CreateSummaryWithNationalTax(2026, 6);
        var document = DarfDocument.CreateFromSummary(summary, Guid.NewGuid(), DateTimeOffset.UtcNow);

        var export = FiscalDocumentExport.ToJsonFile(document);

        Assert.Equal("darf-2026-06.json", export.FileName);
        Assert.Contains(BrazilianFiscalRevenueCodes.GainOnCapitalCryptoNational, export.Content);
        Assert.Contains("\"dueDate\": \"2026-07-31\"", export.Content);
    }

    [Fact]
    public void DeCripto_export_uses_decripto_file_prefix()
    {
        var summary = CreateSummaryWithNationalTax(2026, 7);
        summary.SetExteriorFigures(5_000m, 1, 0m, 200m, 200m, 30m);
        summary.SetIn2291Bases(3_000m, 2_000m);
        var report = DeCriptoReport.CreateFromSummary(summary, Guid.NewGuid(), DateTimeOffset.UtcNow);

        var export = FiscalDocumentExport.ToJsonFile(report);

        Assert.Equal("decripto-2026-07.json", export.FileName);
        Assert.Contains("\"baseExchangeBrl\": 3000", export.Content);
    }

    private static Domain.Reporting.MonthlyTaxSummary CreateSummaryWithNationalTax(int year, int month)
    {
        var summary = Domain.Reporting.MonthlyTaxSummary.Create(Guid.NewGuid(), OwnerId, year, month);
        summary.MarkAsCalculating();
        summary.SetNationalFigures(50_000m, 2, 10m, 5_000m, 15m, 750m);
        summary.SetExteriorFigures(0m, 0, 0m, 0m, 0m, 0m);
        summary.MarkAsCalculated(DateTimeOffset.UtcNow);
        return summary;
    }
}