namespace CryptoTaxBR.Domain.Tax;

public sealed record TaxableDisposalLine(
    TaxCustodyScope Scope,
    In2291CustodyChannel? In2291Channel,
    decimal ProceedsBrl,
    decimal RealizedResultBrl,
    bool IsFeeDisposal);

public sealed record MonthlyTaxFiguresResult(
    int Year,
    int Month,
    decimal TotalDisposalsNationalBrl,
    int TransactionCountNational,
    decimal TotalFeesNationalBrl,
    decimal ProfitOrLossNationalBrl,
    decimal TaxRateNationalPercent,
    decimal TaxDueNationalBrl,
    decimal TotalDisposalsExteriorBrl,
    int TransactionCountExterior,
    decimal TotalFeesExteriorBrl,
    decimal ProfitOrLossExteriorBrl,
    decimal AccumulatedProfitOrLossExteriorBrl,
    decimal TaxDueExteriorBrl,
    decimal? BaseIn2291ExchangeBrl,
    decimal? BaseIn2291BlockchainBrl);

public static class MonthlyTaxFiguresCalculator
{
    public static MonthlyTaxFiguresResult Calculate(
        int year,
        int month,
        IEnumerable<TaxableDisposalLine> lines,
        decimal accumulatedExteriorProfitOrLossBeforeMonthBrl)
    {
        var national = new Bucket();
        var exterior = new Bucket();
        decimal? exchangeBase = null;
        decimal? blockchainBase = null;
        var trackIn2291 = BrazilianIndividualCryptoTaxRules.AppliesIn2291MonthlyBases(year, month);

        foreach (var line in lines)
        {
            var bucket = TaxCustodyScopeRules.ForMonthlyTaxAggregation(line.Scope) == TaxCustodyScope.National
                ? national
                : exterior;
            bucket.TransactionCount++;
            bucket.ProfitOrLoss += line.RealizedResultBrl;

            if (line.IsFeeDisposal)
            {
                bucket.Fees += -line.RealizedResultBrl;
            }
            else
            {
                bucket.Disposals += line.ProceedsBrl;
            }

            if (trackIn2291
                && TaxCustodyScopeRules.ForMonthlyTaxAggregation(line.Scope) == TaxCustodyScope.Exterior
                && line.In2291Channel is not null)
            {
                var proceeds = line.ProceedsBrl;
                if (line.In2291Channel == In2291CustodyChannel.Exchange)
                {
                    exchangeBase = (exchangeBase ?? 0m) + proceeds;
                }
                else
                {
                    blockchainBase = (blockchainBase ?? 0m) + proceeds;
                }
            }
        }

        var (nationalRate, nationalTax) = BrazilianIndividualCryptoTaxRules.CalculateNationalMonthlyTax(
            national.Disposals,
            national.ProfitOrLoss);

        var exteriorTax = BrazilianIndividualCryptoTaxRules.CalculateExteriorMonthlyTax(exterior.ProfitOrLoss);
        var accumulatedExterior = accumulatedExteriorProfitOrLossBeforeMonthBrl + exterior.ProfitOrLoss;

        return new MonthlyTaxFiguresResult(
            year,
            month,
            national.Disposals,
            national.TransactionCount,
            national.Fees,
            national.ProfitOrLoss,
            nationalRate,
            nationalTax,
            exterior.Disposals,
            exterior.TransactionCount,
            exterior.Fees,
            exterior.ProfitOrLoss,
            accumulatedExterior,
            exteriorTax,
            exchangeBase,
            blockchainBase);
    }

    private sealed class Bucket
    {
        public decimal Disposals;

        public int TransactionCount;

        public decimal Fees;

        public decimal ProfitOrLoss;
    }
}