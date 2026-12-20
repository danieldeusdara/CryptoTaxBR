using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Features.Reconciliation;
using CryptoTaxBR.Domain.Reconciliation;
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

    [Fact]
    public void Same_transaction_hash_increases_confidence_and_uses_hash_method()
    {
        var assetId = Guid.NewGuid();
        var baseTime = DateTimeOffset.UtcNow;
        const string hash = "0xabc123";

        var outgoing = new OwnTransferLegCandidate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            assetId,
            2m,
            baseTime,
            TransactionType.Withdrawal,
            LegDirection.Out,
            TransactionHash: hash);

        var incoming = new OwnTransferLegCandidate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            assetId,
            2m,
            baseTime.AddHours(1),
            TransactionType.Deposit,
            LegDirection.In,
            TransactionHash: hash);

        var pairs = OwnTransferMatcher.FindPairs([outgoing], [incoming], 0.5m, TimeSpan.FromHours(48));

        Assert.Single(pairs);
        Assert.Equal(TransferMatchMethod.Hash, pairs[0].MatchMethod);
        Assert.True(pairs[0].ConfidenceScore >= 0.9m);
    }

    [Fact]
    public void Same_network_id_adds_confidence_bonus()
    {
        var assetId = Guid.NewGuid();
        var networkId = Guid.NewGuid();
        var baseTime = DateTimeOffset.UtcNow;

        var outgoing = new OwnTransferLegCandidate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            assetId,
            1m,
            baseTime,
            TransactionType.Withdrawal,
            LegDirection.Out,
            NetworkId: networkId);

        var incoming = new OwnTransferLegCandidate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            assetId,
            1m,
            baseTime.AddHours(3),
            TransactionType.Deposit,
            LegDirection.In,
            NetworkId: networkId);

        var pairs = OwnTransferMatcher.FindPairs([outgoing], [incoming], 0.5m, TimeSpan.FromHours(48));
        var baselineOutgoing = outgoing with { NetworkId = null };
        var baselineIncoming = incoming with { NetworkId = null };
        var baseline = OwnTransferMatcher.FindPairs([baselineOutgoing], [baselineIncoming], 0.5m, TimeSpan.FromHours(48));

        Assert.Single(pairs);
        Assert.Single(baseline);
        Assert.True(pairs[0].ConfidenceScore > baseline[0].ConfidenceScore);
    }

    [Fact]
    public void CreateSuggestedMatch_marks_low_confidence_as_needs_review()
    {
        var assetId = Guid.NewGuid();
        var baseTime = DateTimeOffset.UtcNow;

        var outgoing = new OwnTransferLegCandidate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            assetId,
            1m,
            baseTime,
            TransactionType.Withdrawal,
            LegDirection.Out);

        var incoming = new OwnTransferLegCandidate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            assetId,
            1.004m,
            baseTime.AddHours(40),
            TransactionType.Deposit,
            LegDirection.In);

        var pairs = OwnTransferMatcher.FindPairs([outgoing], [incoming], 0.5m, TimeSpan.FromHours(48));
        Assert.Single(pairs);

        var match = OwnTransferMatcher.CreateSuggestedMatch(ownerId: Guid.NewGuid(), pairs[0]);
        Assert.True(match.ConfidenceScore < OwnTransferMatchingSettings.ReviewThreshold);
        Assert.Equal(TransferMatchStatus.NeedsReview, match.Status);
    }

    [Fact]
    public void Skips_blocked_pairs()
    {
        var assetId = Guid.NewGuid();
        var baseTime = DateTimeOffset.UtcNow;
        var outgoingTx = Guid.NewGuid();
        var incomingTx = Guid.NewGuid();

        var outgoing = new OwnTransferLegCandidate(
            Guid.NewGuid(),
            outgoingTx,
            assetId,
            1m,
            baseTime,
            TransactionType.Withdrawal,
            LegDirection.Out);

        var incoming = new OwnTransferLegCandidate(
            Guid.NewGuid(),
            incomingTx,
            assetId,
            1m,
            baseTime.AddHours(1),
            TransactionType.Deposit,
            LegDirection.In);

        var blocked = new HashSet<(Guid, Guid)> { (outgoingTx, incomingTx) };
        var pairs = OwnTransferMatcher.FindPairs([outgoing], [incoming], 0.5m, TimeSpan.FromHours(48), blocked);

        Assert.Empty(pairs);
    }
}