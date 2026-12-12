using CryptoTaxBR.Domain.Tax;

namespace CryptoTaxBR.Domain.Tests.Tax;

public sealed class BrazilianIndividualCryptoTaxRulesTests
{
    [Fact]
    public void National_tax_is_zero_when_disposals_are_within_exemption()
    {
        var (rate, tax) = BrazilianIndividualCryptoTaxRules.CalculateNationalMonthlyTax(34_999.99m, 10_000m);

        Assert.Equal(0m, rate);
        Assert.Equal(0m, tax);
    }

    [Fact]
    public void National_tax_applies_fifteen_percent_on_gain_above_exemption_threshold()
    {
        var (rate, tax) = BrazilianIndividualCryptoTaxRules.CalculateNationalMonthlyTax(40_000m, 2_000m);

        Assert.Equal(15m, rate);
        Assert.Equal(300m, tax);
    }

    [Fact]
    public void National_tax_is_zero_on_loss_even_above_exemption_threshold()
    {
        var (rate, tax) = BrazilianIndividualCryptoTaxRules.CalculateNationalMonthlyTax(50_000m, -1_000m);

        Assert.Equal(15m, rate);
        Assert.Equal(0m, tax);
    }

    [Fact]
    public void Exterior_tax_ignores_monthly_disposal_exemption()
    {
        var tax = BrazilianIndividualCryptoTaxRules.CalculateExteriorMonthlyTax(500m);

        Assert.Equal(75m, tax);
    }

    [Theory]
    [InlineData(2026, 6, false)]
    [InlineData(2026, 7, true)]
    [InlineData(2027, 1, true)]
    public void In2291_bases_apply_from_july_2026(int year, int month, bool expected)
    {
        Assert.Equal(expected, BrazilianIndividualCryptoTaxRules.AppliesIn2291MonthlyBases(year, month));
    }
}