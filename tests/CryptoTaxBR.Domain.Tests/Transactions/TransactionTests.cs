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
}