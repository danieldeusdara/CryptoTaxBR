using System.Text.Json;
using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Reconciliation;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Reconciliation;

public sealed record OwnTransferPairCandidate(
    OwnTransferLegCandidate Outgoing,
    OwnTransferLegCandidate Incoming,
    decimal ConfidenceScore,
    string EvidenceJson,
    TransferMatchMethod MatchMethod);

public static class OwnTransferMatcher
{
    public static IReadOnlyList<OwnTransferPairCandidate> FindPairs(
        IReadOnlyList<OwnTransferLegCandidate> outgoingLegs,
        IReadOnlyList<OwnTransferLegCandidate> incomingLegs,
        decimal quantityTolerancePercent,
        TimeSpan timeWindow,
        IReadOnlySet<(Guid OutgoingTransactionId, Guid IncomingTransactionId)>? blockedPairs = null)
    {
        var toleranceRatio = quantityTolerancePercent / 100m;
        var availableIncoming = incomingLegs.ToList();
        var pairs = new List<OwnTransferPairCandidate>();
        blockedPairs ??= new HashSet<(Guid, Guid)>();

        var orderedOutgoing = outgoingLegs
            .OrderBy(leg => leg.OccurredAt)
            .ToList();

        foreach (var outgoing in orderedOutgoing)
        {
            OwnTransferLegCandidate? bestIncoming = null;
            decimal bestConfidence = -1m;
            string? bestEvidence = null;
            TransferMatchMethod bestMethod = TransferMatchMethod.AmountTime;

            foreach (var incoming in availableIncoming)
            {
                if (incoming.AssetId != outgoing.AssetId)
                {
                    continue;
                }

                if (blockedPairs.Contains((outgoing.TransactionId, incoming.TransactionId)))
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

                var (confidence, method, reasons) = ComputeConfidenceWithSignals(
                    outgoing,
                    incoming,
                    relativeDelta,
                    toleranceRatio,
                    absTimeDelta,
                    timeWindow);

                if (confidence <= bestConfidence)
                {
                    continue;
                }

                bestIncoming = incoming;
                bestConfidence = confidence;
                bestMethod = method;
                bestEvidence = BuildEvidenceJson(outgoing, incoming, relativeDelta, timeDelta, reasons);
            }

            if (bestIncoming is null)
            {
                continue;
            }

            pairs.Add(new OwnTransferPairCandidate(outgoing, bestIncoming, bestConfidence, bestEvidence!, bestMethod));
            availableIncoming.Remove(bestIncoming);
        }

        return pairs;
    }

    public static TransferMatch CreateSuggestedMatch(
        Guid ownerId,
        OwnTransferPairCandidate pair,
        decimal reviewThreshold = OwnTransferMatchingSettings.ReviewThreshold) =>
        TransferMatch.CreateForReview(
            Guid.NewGuid(),
            ownerId,
            pair.Outgoing.TransactionId,
            pair.Incoming.TransactionId,
            pair.MatchMethod,
            pair.ConfidenceScore,
            pair.EvidenceJson,
            reviewThreshold);

    private static (decimal Confidence, TransferMatchMethod Method, IReadOnlyList<string> Reasons) ComputeConfidenceWithSignals(
        OwnTransferLegCandidate outgoing,
        OwnTransferLegCandidate incoming,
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

        var baseScore = Clamp((quantityScore * 0.55m) + (timeScore * 0.25m), 0m, 1m);
        var reasons = new List<string>
        {
            "Mesmo ativo.",
            "Quantidade dentro da tolerância configurada.",
            "Data/hora dentro da janela configurada.",
        };

        var method = TransferMatchMethod.AmountTime;
        var bonus = 0m;

        if (HasMatchingHash(outgoing.TransactionHash, incoming.TransactionHash))
        {
            bonus += 0.25m;
            method = TransferMatchMethod.Hash;
            reasons.Add("Mesmo hash de transação on-chain.");
        }

        if (outgoing.NetworkId is Guid outgoingNetwork
            && incoming.NetworkId is Guid incomingNetwork
            && outgoingNetwork == incomingNetwork)
        {
            bonus += 0.08m;
            reasons.Add("Mesma rede (NetworkId).");
        }

        if (outgoing.WalletId is Guid outgoingWallet
            && incoming.WalletId is Guid incomingWallet
            && outgoingWallet != incomingWallet)
        {
            bonus += 0.07m;
            reasons.Add("Carteiras diferentes do mesmo titular (transferência interna típica).");
        }
        else if (outgoing.WalletId is Guid singleWallet
                 && incoming.WalletId is Guid otherWallet
                 && singleWallet == otherWallet)
        {
            bonus += 0.03m;
            reasons.Add("Mesma carteira vinculada nas duas transações.");
        }

        if (outgoing.WalletId is not null && incoming.WalletId is not null)
        {
            reasons.Add("Ambas as transações têm carteira identificada.");
        }

        return (Clamp(baseScore + bonus, 0m, 1m), method, reasons);
    }

    private static bool HasMatchingHash(string? outgoingHash, string? incomingHash)
    {
        if (string.IsNullOrWhiteSpace(outgoingHash) || string.IsNullOrWhiteSpace(incomingHash))
        {
            return false;
        }

        return string.Equals(
            outgoingHash.Trim(),
            incomingHash.Trim(),
            StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildEvidenceJson(
        OwnTransferLegCandidate outgoing,
        OwnTransferLegCandidate incoming,
        decimal relativeQuantityDelta,
        TimeSpan timeDelta,
        IReadOnlyList<string> reasons)
    {
        var payload = new
        {
            outgoingLegId = outgoing.LegId,
            incomingLegId = incoming.LegId,
            outgoingTransactionId = outgoing.TransactionId,
            incomingTransactionId = incoming.TransactionId,
            outgoingQuantity = outgoing.Quantity,
            incomingQuantity = incoming.Quantity,
            outgoingNetworkId = outgoing.NetworkId,
            incomingNetworkId = incoming.NetworkId,
            outgoingWalletId = outgoing.WalletId,
            incomingWalletId = incoming.WalletId,
            outgoingTransactionHash = outgoing.TransactionHash,
            incomingTransactionHash = incoming.TransactionHash,
            relativeQuantityDeltaPercent = relativeQuantityDelta * 100m,
            timeDeltaHours = (decimal)timeDelta.TotalHours,
            reasons,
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