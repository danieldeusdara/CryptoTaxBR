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

    public static DateOnly GetYearEndReferenceDate(int year) => new(year, 12, 31);

    public static bool IsOnOrBeforeReferenceDate(DateTimeOffset instant, DateOnly referenceDate)
    {
        var local = TimeZoneInfo.ConvertTime(instant, ReportingZone);
        var occurred = DateOnly.FromDateTime(local.DateTime);
        return occurred <= referenceDate;
    }

    public static DateTimeOffset GetReferenceDateEndInstant(DateOnly referenceDate)
    {
        var endLocal = referenceDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Unspecified);
        var offset = ReportingZone.GetUtcOffset(endLocal);
        return new DateTimeOffset(endLocal, offset);
    }
}