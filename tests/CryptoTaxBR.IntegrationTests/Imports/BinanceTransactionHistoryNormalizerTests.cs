using CryptoTaxBR.Application.Features.Imports;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.IntegrationTests.Imports;

public sealed class BinanceTransactionHistoryNormalizerTests
{
    [Fact]
    public void NormalizeGroup_maps_spend_buy_fee_to_trade_with_three_legs()
    {
        var batchId = Guid.NewGuid();
        var at = new DateTimeOffset(2026, 10, 4, 20, 28, 52, TimeSpan.Zero);
        var lines = new List<BinanceTransactionHistoryLine>
        {
            new(Guid.NewGuid(), "a", at, "Spot", "Transaction Spend", "BRL", -1500.059m, null),
            new(Guid.NewGuid(), "b", at, "Spot", "Transaction Buy", "AVAX", 25.73m, null),
            new(Guid.NewGuid(), "c", at, "Spot", "Transaction Fee", "AVAX", -0.02573m, null),
        };

        var normalizer = new BinanceTransactionHistoryNormalizer();
        var draft = normalizer.NormalizeGroup(batchId, "Spot", at, lines);

        Assert.Equal(TransactionType.Trade, draft.TransactionType);
        Assert.Equal(TransactionStatus.Normalized, draft.Status);
        Assert.Equal(3, draft.Legs.Count);
        Assert.Contains(draft.Legs, leg => leg.CoinSymbol == "BRL" && leg.Direction == LegDirection.Out);
        Assert.Contains(draft.Legs, leg => leg.CoinSymbol == "AVAX" && leg.Direction == LegDirection.In);
        Assert.Contains(draft.Legs, leg => leg.Notes == "fee" && leg.Direction == LegDirection.Out);
    }
}