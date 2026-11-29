using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Owners;

namespace CryptoTaxBR.Domain.Tests.Catalog;

public sealed class OwnerProfileTests
{
    [Fact]
    public void Reporting_currency_and_timezone_use_the_brazilian_defaults()
    {
        var owner = OwnerProfile.Create(
            Guid.NewGuid(),
            "Daniel",
            "br",
            taxResidence: " ",
            createdAt: new DateTimeOffset(2026, 11, 29, 15, 0, 0, TimeSpan.Zero));

        Assert.Equal("BR", owner.CountryCode);
        Assert.Null(owner.TaxResidence);
        Assert.Equal("BRL", owner.ReportingCurrency);
        Assert.Equal("America/Sao_Paulo", owner.ReportingTimezone);
        Assert.Equal(OwnerProfile.DefaultReportingCurrency, owner.ReportingCurrency);
        Assert.Equal(OwnerProfile.DefaultReportingTimezone, owner.ReportingTimezone);
    }

    [Fact]
    public void Country_code_must_be_two_letters()
    {
        var exception = Assert.Throws<DomainException>(() => OwnerProfile.Create(
            Guid.NewGuid(),
            "Daniel",
            "BRA",
            null,
            DateTimeOffset.UtcNow));

        Assert.Equal("CountryCodeInvalid", exception.Code);
    }
}
