using CryptoTaxBR.Application.Features.Accounting;
using CryptoTaxBR.Domain.Accounting;
using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Tests.Accounting;

public sealed class WeightedAverageAccountingEngineTests
{
    [Fact]
    public void Buy_and_sell_generates_realized_gain()
    {
        var ownerId = Guid.NewGuid();
        var brlId = Guid.NewGuid();
        var btcId = Guid.NewGuid();
        var assets = new Dictionary<Guid, Asset>
        {
            [brlId] = CreateFiat(brlId, "BRL"),
            [btcId] = CreateExchange(btcId, "BTC"),
        };

        var buy = CreateTrade(
            ownerId,
            new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero),
            spends: [(brlId, 100m)],
            buys: [(btcId, 1m)]);

        var sell = CreateTrade(
            ownerId,
            new DateTimeOffset(2024, 2, 1, 0, 0, 0, TimeSpan.Zero),
            spends: [(btcId, 1m)],
            buys: [(brlId, 150m)]);

        var engine = new WeightedAverageAccountingEngine();
        var result = engine.Calculate(
            ownerId,
            Guid.NewGuid(),
            [buy, sell],
            assets,
            periodStart: null,
            periodEnd: null,
            DateTimeOffset.UtcNow);

        Assert.Single(result.Disposals);
        Assert.Equal(50m, result.GainLosses.Single().RealizedResultBrl);
    }

    [Fact]
    public void On_chain_deposit_emits_portuguese_cost_warning()
    {
        var ownerId = Guid.NewGuid();
        var ethId = Guid.NewGuid();
        var assets = new Dictionary<Guid, Asset>
        {
            [ethId] = CreateExchange(ethId, "ETH"),
        };

        var deposit = Transaction.CreateFromBlockchain(
            Guid.NewGuid(),
            ownerId,
            Guid.NewGuid(),
            "fp",
            Guid.NewGuid(),
            "ext",
            "0xdeposit",
            eventIndex: 0,
            TransactionType.Deposit,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            TransactionStatus.Normalized,
            description: null);
        deposit.AddLeg(Guid.NewGuid(), ethId, LegDirection.In, 1m);

        var engine = new WeightedAverageAccountingEngine();
        var result = engine.Calculate(
            ownerId,
            Guid.NewGuid(),
            [deposit],
            assets,
            null,
            null,
            DateTimeOffset.UtcNow);

        Assert.Contains(result.Warnings, warning => warning.Contains("0xdeposit", StringComparison.Ordinal));
        Assert.Contains(result.Warnings, warning => warning.Contains("custo de aquisição", StringComparison.Ordinal));
    }

    [Fact]
    public void Own_transfer_is_skipped()
    {
        var ownerId = Guid.NewGuid();
        var transaction = Transaction.CreateFromImport(
            Guid.NewGuid(),
            ownerId,
            Guid.NewGuid(),
            null,
            "ext",
            TransactionType.Deposit,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            TransactionStatus.Reconciled,
            null);

        transaction.MarkAsOwnTransferReconciled(1m);

        var engine = new WeightedAverageAccountingEngine();
        var result = engine.Calculate(
            ownerId,
            Guid.NewGuid(),
            [transaction],
            new Dictionary<Guid, Asset>(),
            null,
            null,
            DateTimeOffset.UtcNow);

        Assert.Equal(1, result.SkippedOwnTransferCount);
        Assert.Empty(result.Disposals);
    }

    private static Asset CreateFiat(Guid id, string symbol)
    {
        var asset = Asset.CreateFiat(
            id,
            symbol,
            symbol,
            symbol,
            2,
            "test",
            DateTimeOffset.UtcNow);
        return asset;
    }

    private static Asset CreateExchange(Guid id, string symbol) =>
        Asset.CreateExchangeAsset(id, "binance", symbol, symbol, symbol, null, "test", DateTimeOffset.UtcNow);

    private static Transaction CreateTrade(
        Guid ownerId,
        DateTimeOffset occurredAt,
        (Guid AssetId, decimal Qty)[] spends,
        (Guid AssetId, decimal Qty)[] buys)
    {
        var transaction = Transaction.CreateFromImport(
            Guid.NewGuid(),
            ownerId,
            Guid.NewGuid(),
            null,
            Guid.NewGuid().ToString(),
            TransactionType.Trade,
            occurredAt,
            occurredAt,
            TransactionStatus.Normalized,
            "test trade");

        foreach (var leg in spends)
        {
            transaction.AddLeg(Guid.NewGuid(), leg.AssetId, LegDirection.Out, leg.Qty);
        }

        foreach (var leg in buys)
        {
            transaction.AddLeg(Guid.NewGuid(), leg.AssetId, LegDirection.In, leg.Qty);
        }

        return transaction;
    }
}