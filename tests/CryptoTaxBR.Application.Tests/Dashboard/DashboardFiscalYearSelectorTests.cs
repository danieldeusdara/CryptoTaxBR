using CryptoTaxBR.Application.Features.Dashboard;

namespace CryptoTaxBR.Application.Tests.Dashboard;

public sealed class DashboardFiscalYearSelectorTests
{
    [Fact]
    public void SelectDisplayYear_prefers_current_calendar_year_when_summaries_exist()
    {
        var selected = DashboardFiscalYearSelector.SelectDisplayYear([2024, 2025, 2026], 2026);

        Assert.Equal(2026, selected);
    }

    [Fact]
    public void SelectDisplayYear_uses_latest_year_when_current_year_has_no_summaries()
    {
        var selected = DashboardFiscalYearSelector.SelectDisplayYear([2023, 2024, 2025], 2026);

        Assert.Equal(2025, selected);
    }

    [Fact]
    public void SelectDisplayYear_returns_null_when_no_summaries()
    {
        var selected = DashboardFiscalYearSelector.SelectDisplayYear([], 2026);

        Assert.Null(selected);
    }
}