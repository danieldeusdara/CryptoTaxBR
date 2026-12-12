using CryptoTaxBR.Domain.Owners;

namespace CryptoTaxBR.Application.Common;

public static class BrazilReportingCalendar
{
    private static readonly TimeZoneInfo ReportingZone =
        TimeZoneInfo.FindSystemTimeZoneById(OwnerProfile.DefaultReportingTimezone);

    public static (int Year, int Month) GetYearMonth(DateTimeOffset instant)
    {
        var local = TimeZoneInfo.ConvertTime(instant, ReportingZone);
        return (local.Year, local.Month);
    }
}