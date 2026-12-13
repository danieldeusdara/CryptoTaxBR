using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Reporting;
using CryptoTaxBR.Domain.Reporting.FiscalDocuments;

namespace CryptoTaxBR.Domain.Tests.Reporting.FiscalDocuments;

public sealed class FiscalDocumentFromSummaryTests
{
    private static readonly Guid OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static MonthlyTaxSummary CreateCalculatedSummary(int year, int month)
    {
        var summary = MonthlyTaxSummary.Create(Guid.NewGuid(), OwnerId, year, month);
        summary.MarkAsCalculating();
        summary.SetNationalFigures(50_000m, 2, 10m, 5_000m, 15m, 750m);
        summary.SetExteriorFigures(0m, 0, 0m, 0m, 0m, 0m);
        summary.MarkAsCalculated(DateTimeOffset.UtcNow);
        return summary;
    }

    [Fact]
    public void Gcap_requires_national_tax_due()
    {
        var summary = CreateCalculatedSummary(2026, 3);
        summary.SetNationalFigures(10_000m, 1, 0m, 100m, 0m, 0m);

        var exception = Assert.Throws<DomainException>(() =>
            GcapDocument.CreateFromSummary(summary, Guid.NewGuid(), DateTimeOffset.UtcNow));

        Assert.Equal("FiscalDocumentNotApplicable", exception.Code);
    }

    [Fact]
    public void Gcap_maps_national_figures()
    {
        var summary = CreateCalculatedSummary(2026, 3);
        var document = GcapDocument.CreateFromSummary(summary, Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.Equal(50_000m, document.TotalDisposalsBrl);
        Assert.Equal(750m, document.TaxDueBrl);
        Assert.Equal(5_000m, document.TaxableGainBrl);
    }

    [Fact]
    public void Darf_uses_revenue_code_and_due_date()
    {
        var summary = CreateCalculatedSummary(2026, 6);
        var document = DarfDocument.CreateFromSummary(summary, Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.Equal(BrazilianFiscalRevenueCodes.GainOnCapitalCryptoNational, document.RevenueCode);
        Assert.Equal(750m, document.PrincipalAmountBrl);
        Assert.Equal(new DateOnly(2026, 7, 31), document.DueDate);
    }

    [Fact]
    public void DeCripto_rejected_before_july_2026()
    {
        var summary = CreateCalculatedSummary(2026, 6);
        summary.SetIn2291Bases(100m, 50m);

        var exception = Assert.Throws<DomainException>(() =>
            DeCriptoReport.CreateFromSummary(summary, Guid.NewGuid(), DateTimeOffset.UtcNow));

        Assert.Equal("FiscalDocumentNotApplicable", exception.Code);
    }

    [Fact]
    public void DeCripto_maps_in2291_bases_from_july_2026()
    {
        var summary = CreateCalculatedSummary(2026, 7);
        summary.SetExteriorFigures(20_000m, 3, 5m, 1_000m, 1_000m, 150m);
        summary.SetIn2291Bases(12_000m, 8_000m);

        var report = DeCriptoReport.CreateFromSummary(summary, Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.Equal(12_000m, report.BaseExchangeBrl);
        Assert.Equal(8_000m, report.BaseBlockchainBrl);
        Assert.Equal(3, report.TransactionCountExterior);
    }
}