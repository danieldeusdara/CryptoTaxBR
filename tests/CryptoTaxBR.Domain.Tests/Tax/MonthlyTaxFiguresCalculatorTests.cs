using CryptoTaxBR.Domain.Tax;

namespace CryptoTaxBR.Domain.Tests.Tax;

public sealed class MonthlyTaxFiguresCalculatorTests
{
    [Fact]
    public void Calculator_splits_national_and_exterior_and_accumulates_exterior()
    {
        var lines = new[]
        {
            new TaxableDisposalLine(TaxCustodyScope.National, null, 10_000m, 100m, false),
            new TaxableDisposalLine(TaxCustodyScope.Exterior, In2291CustodyChannel.Exchange, 5_000m, 200m, false),
        };

        var result = MonthlyTaxFiguresCalculator.Calculate(2026, 8, lines, 50m);

        Assert.Equal(10_000m, result.TotalDisposalsNationalBrl);
        Assert.Equal(0m, result.TaxDueNationalBrl);
        Assert.Equal(5_000m, result.TotalDisposalsExteriorBrl);
        Assert.Equal(250m, result.AccumulatedProfitOrLossExteriorBrl);
        Assert.Equal(30m, result.TaxDueExteriorBrl);
        Assert.Equal(5_000m, result.BaseIn2291ExchangeBrl);
    }

    [Fact]
    public void Calculator_fills_in2291_blockchain_base_for_exterior_blockchain_channel()
    {
        var lines = new[]
        {
            new TaxableDisposalLine(
                TaxCustodyScope.Exterior,
                In2291CustodyChannel.Blockchain,
                12_000m,
                300m,
                false),
        };

        var result = MonthlyTaxFiguresCalculator.Calculate(2026, 8, lines, 0m);

        Assert.Equal(12_000m, result.BaseIn2291BlockchainBrl);
        Assert.Equal(0m, result.TotalDisposalsNationalBrl);
        Assert.Equal(12_000m, result.TotalDisposalsExteriorBrl);
    }

    [Fact]
    public void Calculator_treats_blockchain_scope_as_national_bucket()
    {
        var lines = new[]
        {
            new TaxableDisposalLine(TaxCustodyScope.Blockchain, null, 40_000m, 1_000m, false),
        };

        var result = MonthlyTaxFiguresCalculator.Calculate(2026, 3, lines, 0m);

        Assert.Equal(40_000m, result.TotalDisposalsNationalBrl);
        Assert.Equal(150m, result.TaxDueNationalBrl);
        Assert.Equal(0m, result.TotalDisposalsExteriorBrl);
    }
}