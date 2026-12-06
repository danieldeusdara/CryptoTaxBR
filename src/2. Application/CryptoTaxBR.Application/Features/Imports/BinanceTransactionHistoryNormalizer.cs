using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Imports;

/// <summary>
/// Groups rows from Binance Transaction History into canonical transaction drafts.
/// </summary>
public sealed class BinanceTransactionHistoryNormalizer
{
    public NormalizedTransactionDraft NormalizeGroup(
        Guid importBatchId,
        string account,
        DateTimeOffset occurredAtUtc,
        IReadOnlyList<BinanceTransactionHistoryLine> lines)
    {
        if (lines.Count == 0)
        {
            throw new InvalidOperationException("Cannot normalize an empty transaction group.");
        }

        var externalId = BuildExternalId(importBatchId, account, occurredAtUtc);
        var spends = lines.Where(IsSpend).ToList();
        var buys = lines.Where(IsBuy).ToList();
        var fees = lines.Where(IsFee).ToList();
        var deposits = lines.Where(IsDeposit).ToList();
        var withdrawals = lines.Where(IsWithdrawal).ToList();

        if (spends.Count > 0 && buys.Count > 0)
        {
            return BuildTrade(externalId, lines, spends, buys, fees);
        }

        if (deposits.Count == 1 && lines.Count == 1)
        {
            return BuildSingleMovement(TransactionType.Deposit, TransactionStatus.Normalized, externalId, deposits[0], lines);
        }

        if (withdrawals.Count == 1 && lines.Count == 1)
        {
            return BuildSingleMovement(TransactionType.Withdrawal, TransactionStatus.Normalized, externalId, withdrawals[0], lines);
        }

        if (fees.Count > 0 && lines.Count == fees.Count)
        {
            return BuildFeeOnly(externalId, fees, lines);
        }

        return BuildNeedsReview(externalId, lines);
    }

    private static NormalizedTransactionDraft BuildTrade(
        string externalId,
        IReadOnlyList<BinanceTransactionHistoryLine> allLines,
        IReadOnlyList<BinanceTransactionHistoryLine> spends,
        IReadOnlyList<BinanceTransactionHistoryLine> buys,
        IReadOnlyList<BinanceTransactionHistoryLine> fees)
    {
        var legs = new List<NormalizedLegDraft>();
        foreach (var line in spends)
        {
            legs.Add(ToLeg(line, LegDirection.Out, "quote spend"));
        }

        foreach (var line in buys)
        {
            legs.Add(ToLeg(line, LegDirection.In, "asset buy"));
        }

        foreach (var line in fees)
        {
            legs.Add(ToLeg(line, LegDirection.Out, "fee"));
        }

        var primarySource = buys.FirstOrDefault()?.SourceRecordId ?? spends.First().SourceRecordId;
        return new NormalizedTransactionDraft(
            TransactionType.Trade,
            TransactionStatus.Normalized,
            primarySource,
            externalId,
            $"Binance spot trade ({spends.Count} spend, {buys.Count} buy, {fees.Count} fee)",
            legs,
            allLines.Select(line => line.RawSourceRecordId).ToList());
    }

    private static NormalizedTransactionDraft BuildSingleMovement(
        TransactionType transactionType,
        TransactionStatus status,
        string externalId,
        BinanceTransactionHistoryLine line,
        IReadOnlyList<BinanceTransactionHistoryLine> allLines)
    {
        var direction = line.Change >= 0 ? LegDirection.In : LegDirection.Out;
        var legs = new List<NormalizedLegDraft> { ToLeg(line, direction, line.Operation) };
        return new NormalizedTransactionDraft(
            transactionType,
            status,
            line.SourceRecordId,
            externalId,
            line.Operation,
            legs,
            allLines.Select(item => item.RawSourceRecordId).ToList());
    }

    private static NormalizedTransactionDraft BuildFeeOnly(
        string externalId,
        IReadOnlyList<BinanceTransactionHistoryLine> fees,
        IReadOnlyList<BinanceTransactionHistoryLine> allLines)
    {
        var legs = fees.Select(line => ToLeg(line, LegDirection.Out, "fee")).ToList();
        return new NormalizedTransactionDraft(
            TransactionType.Fee,
            TransactionStatus.Normalized,
            fees[0].SourceRecordId,
            externalId,
            "Binance fee",
            legs,
            allLines.Select(line => line.RawSourceRecordId).ToList());
    }

    private static NormalizedTransactionDraft BuildNeedsReview(
        string externalId,
        IReadOnlyList<BinanceTransactionHistoryLine> lines)
    {
        var legs = lines
            .Select(line => ToLeg(line, line.Change >= 0 ? LegDirection.In : LegDirection.Out, line.Operation))
            .ToList();

        return new NormalizedTransactionDraft(
            TransactionType.Unknown,
            TransactionStatus.NeedsReview,
            lines.FirstOrDefault()?.SourceRecordId,
            externalId,
            "Unrecognized Binance transaction group",
            legs,
            lines.Select(line => line.RawSourceRecordId).ToList());
    }

    private static NormalizedLegDraft ToLeg(
        BinanceTransactionHistoryLine line,
        LegDirection direction,
        string? notes)
    {
        var quantity = Math.Abs(line.Change);
        if (quantity <= 0)
        {
            throw new InvalidOperationException($"Line {line.RawSourceRecordId} has zero quantity.");
        }

        var remarkNotes = string.IsNullOrWhiteSpace(line.Remark) ? notes : $"{notes}; {line.Remark}".Trim(';', ' ');
        return new NormalizedLegDraft(
            line.RawSourceRecordId,
            line.Coin,
            direction,
            quantity,
            remarkNotes);
    }

    private static string BuildExternalId(Guid importBatchId, string account, DateTimeOffset occurredAtUtc) =>
        $"binance-tx-group:{importBatchId:N}:{account}:{occurredAtUtc.ToUnixTimeSeconds()}";

    private static bool IsSpend(BinanceTransactionHistoryLine line) =>
        line.Operation.Contains("Spend", StringComparison.OrdinalIgnoreCase);

    private static bool IsBuy(BinanceTransactionHistoryLine line) =>
        line.Operation.Contains("Buy", StringComparison.OrdinalIgnoreCase)
        && !line.Operation.Contains("Spend", StringComparison.OrdinalIgnoreCase);

    private static bool IsFee(BinanceTransactionHistoryLine line) =>
        line.Operation.Contains("Fee", StringComparison.OrdinalIgnoreCase);

    private static bool IsDeposit(BinanceTransactionHistoryLine line) =>
        line.Operation.Contains("Deposit", StringComparison.OrdinalIgnoreCase);

    private static bool IsWithdrawal(BinanceTransactionHistoryLine line) =>
        line.Operation.Contains("Withdrawal", StringComparison.OrdinalIgnoreCase)
        || line.Operation.Contains("Withdraw", StringComparison.OrdinalIgnoreCase);
}