namespace CryptoTaxBR.Domain.Reporting;

public enum MonthlyTaxSummaryStatus
{
    NotCalculated = 1,
    Calculating = 2,
    Calculated = 3,
    Delivered = 4,
    Sent = 5,
}