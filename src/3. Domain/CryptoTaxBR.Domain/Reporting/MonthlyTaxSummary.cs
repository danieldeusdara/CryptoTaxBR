using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Reporting;

public sealed class MonthlyTaxSummary : Entity
{
    private MonthlyTaxSummary()
    {
    }

    private MonthlyTaxSummary(Guid id, Guid ownerId, int year, int month)
        : base(id)
    {
        OwnerId = ownerId;
        Year = year;
        Month = month;
        Status = MonthlyTaxSummaryStatus.NotCalculated;
    }

    public Guid OwnerId { get; private set; }

    public int Year { get; private set; }

    public int Month { get; private set; }

    public MonthlyTaxSummaryStatus Status { get; private set; }

    public decimal TotalDisposalsNationalBrl { get; private set; }

    public int TransactionCountNational { get; private set; }

    public decimal TotalFeesNationalBrl { get; private set; }

    public decimal ProfitOrLossNationalBrl { get; private set; }

    public decimal TaxRateNational { get; private set; }

    public decimal TaxDueNationalBrl { get; private set; }

    public decimal TotalDisposalsExteriorBrl { get; private set; }

    public int TransactionCountExterior { get; private set; }

    public decimal TotalFeesExteriorBrl { get; private set; }

    public decimal ProfitOrLossExteriorBrl { get; private set; }

    public decimal AccumulatedProfitOrLossExteriorBrl { get; private set; }

    public decimal TaxDueExteriorBrl { get; private set; }

    public decimal? BaseIn2291ExchangeBrl { get; private set; }

    public decimal? BaseIn2291BlockchainBrl { get; private set; }

    public string? GcapDocumentId { get; private set; }

    public string? DarfDocumentId { get; private set; }

    public DateTimeOffset? CalculatedAt { get; private set; }

    public DateTimeOffset? DeliveredAt { get; private set; }

    public static MonthlyTaxSummary Create(Guid id, Guid ownerId, int year, int month)
    {
        return new MonthlyTaxSummary(
            id,
            Guard.Required(ownerId, "OwnerIdRequired", "Owner id is required."),
            ValidateYear(year),
            ValidateMonth(month));
    }

    public void MarkAsCalculating()
    {
        if (Status is not (
            MonthlyTaxSummaryStatus.NotCalculated
            or MonthlyTaxSummaryStatus.Calculated
            or MonthlyTaxSummaryStatus.Delivered
            or MonthlyTaxSummaryStatus.Sent))
        {
            throw new DomainException(
                "StatusTransitionInvalid",
                "Summary can only start calculating from not calculated, calculated, delivered or sent status.");
        }

        Status = MonthlyTaxSummaryStatus.Calculating;
    }

    public void MarkAsCalculated(DateTimeOffset calculatedAt)
    {
        var timestamp = Guard.Required(calculatedAt, "TimestampRequired", "Calculation timestamp is required.");
        if (Status is not MonthlyTaxSummaryStatus.Calculating)
        {
            throw new DomainException(
                "StatusTransitionInvalid",
                "Summary can only be marked calculated while calculating.");
        }

        Status = MonthlyTaxSummaryStatus.Calculated;
        CalculatedAt = timestamp;
    }

    public void MarkAsDelivered(DateTimeOffset deliveredAt)
    {
        var timestamp = Guard.Required(deliveredAt, "TimestampRequired", "Delivery timestamp is required.");
        if (Status is not MonthlyTaxSummaryStatus.Calculated)
        {
            throw new DomainException(
                "StatusTransitionInvalid",
                "Summary can only be marked delivered after calculation.");
        }

        Status = MonthlyTaxSummaryStatus.Delivered;
        DeliveredAt = timestamp;
    }

    public void MarkAsSent()
    {
        if (Status is not MonthlyTaxSummaryStatus.Delivered)
        {
            throw new DomainException(
                "StatusTransitionInvalid",
                "Summary can only be marked sent after delivery.");
        }

        Status = MonthlyTaxSummaryStatus.Sent;
    }

    public void AttachDocuments(string? gcapDocumentId, string? darfDocumentId)
    {
        GcapDocumentId = Guard.Optional(gcapDocumentId);
        DarfDocumentId = Guard.Optional(darfDocumentId);
    }

    public void SetNationalFigures(
        decimal totalDisposalsBrl,
        int transactionCount,
        decimal totalFeesBrl,
        decimal profitOrLossBrl,
        decimal taxRate,
        decimal taxDueBrl)
    {
        TotalDisposalsNationalBrl = ValidateNonNegative(totalDisposalsBrl, "TotalDisposalsNationalBrl");
        TransactionCountNational = ValidateNonNegativeCount(transactionCount, "TransactionCountNational");
        TotalFeesNationalBrl = ValidateNonNegative(totalFeesBrl, "TotalFeesNationalBrl");
        ProfitOrLossNationalBrl = profitOrLossBrl;
        TaxRateNational = ValidateNonNegative(taxRate, "TaxRateNational");
        TaxDueNationalBrl = ValidateNonNegative(taxDueBrl, "TaxDueNationalBrl");
    }

    public void SetExteriorFigures(
        decimal totalDisposalsBrl,
        int transactionCount,
        decimal totalFeesBrl,
        decimal profitOrLossBrl,
        decimal accumulatedProfitOrLossBrl,
        decimal taxDueBrl)
    {
        TotalDisposalsExteriorBrl = ValidateNonNegative(totalDisposalsBrl, "TotalDisposalsExteriorBrl");
        TransactionCountExterior = ValidateNonNegativeCount(transactionCount, "TransactionCountExterior");
        TotalFeesExteriorBrl = ValidateNonNegative(totalFeesBrl, "TotalFeesExteriorBrl");
        ProfitOrLossExteriorBrl = profitOrLossBrl;
        AccumulatedProfitOrLossExteriorBrl = accumulatedProfitOrLossBrl;
        TaxDueExteriorBrl = ValidateNonNegative(taxDueBrl, "TaxDueExteriorBrl");
    }

    public void SetIn2291Bases(decimal? exchangeBrl, decimal? blockchainBrl)
    {
        BaseIn2291ExchangeBrl = ValidateOptionalNonNegative(exchangeBrl, "BaseIn2291ExchangeBrl");
        BaseIn2291BlockchainBrl = ValidateOptionalNonNegative(blockchainBrl, "BaseIn2291BlockchainBrl");
    }

    private static int ValidateYear(int year)
    {
        if (year is < 2000 or > 9999)
        {
            throw new DomainException("YearInvalid", "Year must be between 2000 and 9999.");
        }

        return year;
    }

    private static int ValidateMonth(int month)
    {
        if (month is < 1 or > 12)
        {
            throw new DomainException("MonthInvalid", "Month must be between 1 and 12.");
        }

        return month;
    }

    private static decimal ValidateNonNegative(decimal value, string fieldName)
    {
        if (value < 0)
        {
            throw new DomainException(
                "AmountInvalid",
                $"{fieldName} cannot be negative.");
        }

        return value;
    }

    private static int ValidateNonNegativeCount(int value, string fieldName)
    {
        if (value < 0)
        {
            throw new DomainException(
                "CountInvalid",
                $"{fieldName} cannot be negative.");
        }

        return value;
    }

    private static decimal? ValidateOptionalNonNegative(decimal? value, string fieldName)
    {
        if (value is < 0)
        {
            throw new DomainException(
                "AmountInvalid",
                $"{fieldName} cannot be negative.");
        }

        return value;
    }
}