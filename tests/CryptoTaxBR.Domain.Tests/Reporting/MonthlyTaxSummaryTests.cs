using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Reporting;

namespace CryptoTaxBR.Domain.Tests.Reporting;

public sealed class MonthlyTaxSummaryTests
{
    private static readonly Guid OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void Create_rejects_invalid_month(int month)
    {
        var exception = Assert.Throws<DomainException>(() =>
            MonthlyTaxSummary.Create(Guid.NewGuid(), OwnerId, 2026, month));

        Assert.Equal("MonthInvalid", exception.Code);
    }

    [Fact]
    public void Create_accepts_valid_period()
    {
        var summary = MonthlyTaxSummary.Create(Guid.NewGuid(), OwnerId, 2026, 1);

        Assert.Equal(2026, summary.Year);
        Assert.Equal(1, summary.Month);
        Assert.Equal(MonthlyTaxSummaryStatus.NotCalculated, summary.Status);
    }

    [Fact]
    public void SetIn2291Bases_rejects_negative_exchange_base()
    {
        var summary = MonthlyTaxSummary.Create(Guid.NewGuid(), OwnerId, 2026, 6);

        var exception = Assert.Throws<DomainException>(() =>
            summary.SetIn2291Bases(-1m, null));

        Assert.Equal("AmountInvalid", exception.Code);
    }

    [Fact]
    public void SetIn2291Bases_accepts_optional_non_negative_values()
    {
        var summary = MonthlyTaxSummary.Create(Guid.NewGuid(), OwnerId, 2026, 6);

        summary.SetIn2291Bases(500m, 300m);

        Assert.Equal(500m, summary.BaseIn2291ExchangeBrl);
        Assert.Equal(300m, summary.BaseIn2291BlockchainBrl);
    }

    [Fact]
    public void SetNationalFigures_rejects_negative_disposals()
    {
        var summary = MonthlyTaxSummary.Create(Guid.NewGuid(), OwnerId, 2026, 6);

        var exception = Assert.Throws<DomainException>(() =>
            summary.SetNationalFigures(-1m, 0, 0m, 0m, 0m, 0m));

        Assert.Equal("AmountInvalid", exception.Code);
    }

    [Fact]
    public void MarkAsCalculated_requires_calculating_status()
    {
        var summary = MonthlyTaxSummary.Create(Guid.NewGuid(), OwnerId, 2026, 6);
        var now = DateTimeOffset.UtcNow;

        var exception = Assert.Throws<DomainException>(() => summary.MarkAsCalculated(now));

        Assert.Equal("StatusTransitionInvalid", exception.Code);
    }

    [Fact]
    public void Lifecycle_transitions_from_calculating_to_sent()
    {
        var summary = MonthlyTaxSummary.Create(Guid.NewGuid(), OwnerId, 2026, 6);
        var calculatedAt = new DateTimeOffset(2026, 7, 5, 12, 0, 0, TimeSpan.Zero);
        var deliveredAt = calculatedAt.AddDays(2);

        summary.MarkAsCalculating();
        summary.MarkAsCalculated(calculatedAt);
        summary.MarkAsDelivered(deliveredAt);
        summary.MarkAsSent();

        Assert.Equal(MonthlyTaxSummaryStatus.Sent, summary.Status);
        Assert.Equal(calculatedAt, summary.CalculatedAt);
        Assert.Equal(deliveredAt, summary.DeliveredAt);
    }
}