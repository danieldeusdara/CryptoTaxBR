namespace CryptoTaxBR.Application.Features.Dashboard;

public static class DashboardFiscalYearSelector
{
    public static int? SelectDisplayYear(IReadOnlyCollection<int> yearsWithSummaries, int currentCalendarYear)
    {
        if (yearsWithSummaries.Count == 0)
        {
            return null;
        }

        if (yearsWithSummaries.Contains(currentCalendarYear))
        {
            return currentCalendarYear;
        }

        return yearsWithSummaries.Max();
    }
}