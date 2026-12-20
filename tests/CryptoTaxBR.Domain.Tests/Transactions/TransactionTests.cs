using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Domain.Tests.Transactions;

public sealed class TransactionTests
{
    [Fact]
    public void Trade_transaction_can_include_in_and_out_legs()
    {
        var now = DateTimeOffset.UtcNow;
        var transaction = Transaction.CreateFromImport(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            sourceRecordId: "binance-tx:abc",
            externalId: "binance-tx-group:1",
            TransactionType.Trade,
            now,
            now,
            TransactionStatus.Normalized,
            description: "test");

        var assetOut = Guid.NewGuid();
        var assetIn = Guid.NewGuid();

        transaction.AddLeg(Guid.NewGuid(), assetOut, LegDirection.Out, 1500.059m);
        transaction.AddLeg(Guid.NewGuid(), assetIn, LegDirection.In, 25.73m);

        Assert.Equal(2, transaction.Legs.Count);
    }

    [Fact]
    public void Blockchain_transaction_keeps_hash_and_network()
    {
        var now = DateTimeOffset.UtcNow;
        var networkId = Guid.NewGuid();
        var transaction = Transaction.CreateFromBlockchain(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            sourceRecordId: "source-1",
            networkId,
            externalId: "external-1",
            transactionHash: "0xabc",
            eventIndex: 2,
            TransactionType.Deposit,
            now,
            now,
            TransactionStatus.Normalized,
            description: "ethereum");

        Assert.Equal(networkId, transaction.NetworkId);
        Assert.Equal("0xabc", transaction.TransactionHash);
        Assert.Equal(2, transaction.EventIndex);
        Assert.Equal("source-1", transaction.SourceRecordId);
    }

    [Fact]
    public void Blockchain_transaction_rejects_negative_event_index()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.Throws<Domain.Common.DomainException>(() =>
            Transaction.CreateFromBlockchain(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                "source",
                Guid.NewGuid(),
                "external",
                "0xabc",
                eventIndex: -1,
                TransactionType.Deposit,
                now,
                now,
                TransactionStatus.Normalized,
                description: null));
    }

    [Fact]
    public void Leg_rejects_non_positive_quantity()
    {
        Assert.Throws<Domain.Common.DomainException>(() =>
            TransactionLeg.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                LegDirection.In,
                0m));
    }

    [Fact]
    public void Transaction_can_apply_manual_leg_value_brl()
    {
        var now = DateTimeOffset.UtcNow;
        var transaction = Transaction.CreateFromImport(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            "ext",
            TransactionType.Trade,
            now,
            now,
            TransactionStatus.Normalized,
            null);
        var legId = Guid.NewGuid();
        transaction.AddLeg(legId, Guid.NewGuid(), LegDirection.Out, 1m);

        transaction.ApplyManualLegValueBrl(legId, 99.5m);

        var leg = transaction.Legs.Single();
        Assert.Equal(99.5m, leg.ValueBrl);
        Assert.Equal(ValuationStatus.Manual, leg.ValuationStatus);
        Assert.True(transaction.IsUserAdjusted);
    }
}