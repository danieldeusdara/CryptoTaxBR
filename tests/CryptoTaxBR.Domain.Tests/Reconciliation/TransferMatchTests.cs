using CryptoTaxBR.Domain.Reconciliation;

namespace CryptoTaxBR.Domain.Tests.Reconciliation;

public sealed class TransferMatchTests
{
    [Fact]
    public void Suggested_match_can_be_accepted()
    {
        var ownerId = Guid.NewGuid();
        var outgoingId = Guid.NewGuid();
        var incomingId = Guid.NewGuid();
        var match = TransferMatch.CreateSuggested(
            Guid.NewGuid(),
            ownerId,
            outgoingId,
            incomingId,
            TransferMatchMethod.AmountTime,
            confidenceScore: 0.95m,
            evidenceJson: """{"outgoingLegId":"a","incomingLegId":"b"}""");

        match.Accept(DateTimeOffset.UtcNow);

        Assert.Equal(TransferMatchStatus.Accepted, match.Status);
        Assert.NotNull(match.MatchedAt);
    }

    [Fact]
    public void CreateForReview_uses_needs_review_below_threshold()
    {
        var match = TransferMatch.CreateForReview(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            TransferMatchMethod.AmountTime,
            0.5m,
            null,
            reviewThreshold: 0.75m);

        Assert.Equal(TransferMatchStatus.NeedsReview, match.Status);
    }

    [Fact]
    public void Match_rejects_same_outgoing_and_incoming_transaction()
    {
        var transactionId = Guid.NewGuid();
        Assert.Throws<Domain.Common.DomainException>(() =>
            TransferMatch.CreateSuggested(
                Guid.NewGuid(),
                Guid.NewGuid(),
                transactionId,
                transactionId,
                TransferMatchMethod.AmountTime,
                0.5m,
                null));
    }
}