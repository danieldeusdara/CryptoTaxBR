using System.Text.Json;
using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Reconciliation;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Reconciliation;

public sealed record OwnTransferPairCandidate(
    OwnTransferLegCandidate Outgoing,
    OwnTransferLegCandidate Incoming,
    decimal ConfidenceScore,
    string EvidenceJson);

public static class OwnTransferMatcher
{
    public static IReadOnlyList<OwnTransferPairCandidate> FindPairs(
        IReadOnlyList<OwnTransferLegCandidate> outgoingLegs,
        IReadOnlyList<OwnTransferLegCandidate> incomingLegs,
        decimal quantityTolerancePercent,
        TimeSpan timeWindow)
    {
        var toleranceRatio = quantityTolerancePercent / 100m;
        var availableIncoming = incomingLegs.ToList();
        var pairs = new List<OwnTransferPairCandidate>();

        var orderedOutgoing = outgoingLegs
            .OrderBy(leg => leg.OccurredAt)
            .ToList();

        foreach (var outgoing in orderedOutgoing)
        {
            OwnTransferLegCandidate? bestIncoming = null;
            decimal bestConfidence = -1m;
            string? bestEvidence = null;

            foreach (var incoming in availableIncoming)
            {
                if (incoming.AssetId != outgoing.AssetId)
                {
                    continue;
                }

                var timeDelta = incoming.OccurredAt - outgoing.OccurredAt;
                var absTimeDelta = timeDelta.Duration();
                if (absTimeDelta > timeWindow)
                {
                    continue;
                }

                var quantityDelta = Abs(incoming.Quantity - outgoing.Quantity);
                var referenceQuantity = Max(outgoing.Quantity, incoming.Quantity);
                if (referenceQuantity == 0m)
                {
                    continue;
                }

                var relativeDelta = quantityDelta / referenceQuantity;
                if (relativeDelta > toleranceRatio)
                {
                    continue;
                }

                var confidence = ComputeConfidence(relativeDelta, toleranceRatio, absTimeDelta, timeWindow);
                if (confidence <= bestConfidence)
                {
                    continue;
                }

                bestIncoming = incoming;
                bestConfidence = confidence;
                bestEvidence = BuildEvidenceJson(outgoing, incoming, relativeDelta, timeDelta);
            }

            if (bestIncoming is null)
            {
                continue;
            }

            pairs.Add(new OwnTransferPairCandidate(outgoing, bestIncoming, bestConfidence, bestEvidence!));
            availableIncoming.Remove(bestIncoming);
        }

        return pairs;
    }

    public static TransferMatch CreateAcceptedMatch(
        Guid ownerId,
        OwnTransferPairCandidate pair,
        DateTimeOffset acceptedAt)
    {
        var match = TransferMatch.CreateSuggested(
            Guid.NewGuid(),
            ownerId,
            pair.Outgoing.TransactionId,
            pair.Incoming.TransactionId,
            TransferMatchMethod.AmountTime,
            pair.ConfidenceScore,
            pair.EvidenceJson);

        match.Accept(acceptedAt, reviewerNotes: "Auto-matched by amount and time window.");
        return match;
    }

    private static decimal ComputeConfidence(
        decimal relativeQuantityDelta,
        decimal toleranceRatio,
        TimeSpan absTimeDelta,
        TimeSpan timeWindow)
    {
        var quantityScore = 1m - (relativeQuantityDelta / Max(toleranceRatio, 0.0000001m));
        quantityScore = Clamp(quantityScore, 0m, 1m);

        var timeWindowHours = (decimal)timeWindow.TotalHours;
        if (timeWindowHours <= 0m)
        {
            timeWindowHours = 1m;
        }

        var timeRatio = (decimal)absTimeDelta.TotalHours / timeWindowHours;
        var timeScore = 1m - Clamp(timeRatio, 0m, 1m);

        return Clamp((quantityScore * 0.7m) + (timeScore * 0.3m), 0m, 1m);
    }

    private static string BuildEvidenceJson(
        OwnTransferLegCandidate outgoing,
        OwnTransferLegCandidate incoming,
        decimal relativeQuantityDelta,
        TimeSpan timeDelta)
    {
        var payload = new
        {
            outgoingLegId = outgoing.LegId,
            incomingLegId = incoming.LegId,
            outgoingQuantity = outgoing.Quantity,
            incomingQuantity = incoming.Quantity,
            relativeQuantityDeltaPercent = relativeQuantityDelta * 100m,
            timeDeltaHours = (decimal)timeDelta.TotalHours,
            reasons = new[]
            {
                "Same asset identity.",
                "Quantity within configured tolerance.",
                "Timestamp within configured time window.",
            },
        };

        return JsonSerializer.Serialize(payload);
    }

    private static decimal Abs(decimal value) => value < 0m ? -value : value;

    private static decimal Max(decimal left, decimal right) => left >= right ? left : right;

    private static decimal Clamp(decimal value, decimal min, decimal max)
    {
        if (value < min)
        {
            return min;
        }

        return value > max ? max : value;
    }
}