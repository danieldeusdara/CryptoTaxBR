using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Features.Reconciliation;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Tests.Reconciliation;

public sealed class OwnTransferMatcherTests
{
    [Fact]
    public void Matches_with_same_asset_quantity_and_time_window()
    {
        var assetId = Guid.NewGuid();
        var baseTime = new DateTimeOffset(2024, 6, 1, 12, 0, 0, TimeSpan.Zero);

        var outgoing = new OwnTransferLegCandidate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            assetId,
            1.0m,
            baseTime,
            TransactionType.Withdrawal,
            LegDirection.Out);

        var incoming = new OwnTransferLegCandidate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            assetId,
            1.0m,
            baseTime.AddHours(2),
            TransactionType.Deposit,
            LegDirection.In);

        var pairs = OwnTransferMatcher.FindPairs(
            [outgoing],
            [incoming],
            quantityTolerancePercent: 0.5m,
            TimeSpan.FromHours(48));

        Assert.Single(pairs);
        Assert.Equal(outgoing.LegId, pairs[0].Outgoing.LegId);
        Assert.Equal(incoming.LegId, pairs[0].Incoming.LegId);
    }

    [Fact]
    public void Does_not_match_when_quantity_exceeds_tolerance()
    {
        var assetId = Guid.NewGuid();
        var baseTime = DateTimeOffset.UtcNow;

        var outgoing = new OwnTransferLegCandidate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            assetId,
            1.0m,
            baseTime,
            TransactionType.Withdrawal,
            LegDirection.Out);

        var incoming = new OwnTransferLegCandidate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            assetId,
            1.1m,
            baseTime.AddHours(1),
            TransactionType.Deposit,
            LegDirection.In);

        var pairs = OwnTransferMatcher.FindPairs(
            [outgoing],
            [incoming],
            quantityTolerancePercent: 0.5m,
            TimeSpan.FromHours(48));

        Assert.Empty(pairs);
    }
}