using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Application.Features.Tax;
using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Reconciliation;
using CryptoTaxBR.Domain.Tax;
using CryptoTaxBR.Domain.Transactions;
using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Application.Features.Reconciliation;

internal static class TransactionMapper
{
    public static TransactionSummaryResponse ToSummary(
        Transaction transaction,
        IReadOnlyDictionary<Guid, string> assetSymbols,
        TaxCustodyClassificationResult? taxCustodyClassification,
        string? importOriginLabel) =>
        new(
            transaction.Id,
            transaction.OccurredAt,
            transaction.TransactionType.ToString(),
            transaction.Status.ToString(),
            transaction.TaxClassification,
            transaction.AccountingClassification,
            transaction.IsOwnTransfer,
            transaction.Legs
                .Select(leg => new TransactionLegResponse(
                    leg.Id,
                    leg.AssetId,
                    ResolveSymbol(leg.AssetId, assetSymbols),
                    leg.Direction.ToString(),
                    leg.Quantity))
                .ToList(),
            transaction.Description,
            importOriginLabel,
            taxCustodyClassification is null
                ? null
                : TaxCustodyScopeLabels.ToPortuguese(taxCustodyClassification.Scope),
            taxCustodyClassification is null
                ? null
                : TaxCustodyScopeLabels.SourceToPortuguese(taxCustodyClassification.Source),
            taxCustodyClassification?.WarningMessage);

    private static string ResolveSymbol(Guid assetId, IReadOnlyDictionary<Guid, string> assetSymbols) =>
        assetSymbols.TryGetValue(assetId, out var symbol) ? symbol : "desconhecido";
}

public sealed class ReconcileOwnTransfersHandler(
    ITransactionRepository transactions,
    ITransferMatchRepository transferMatches,
    IUnitOfWork unitOfWork)
{
    public Task<Result<ReconcileOwnTransfersResponse>> HandleAsync(
        ReconcileOwnTransfersCommand command,
        CancellationToken cancellationToken) =>
        Result<ReconcileOwnTransfersResponse>.CatchDomainAsync(() => ReconcileAsync(command, cancellationToken));

    private async Task<Result<ReconcileOwnTransfersResponse>> ReconcileAsync(
        ReconcileOwnTransfersCommand command,
        CancellationToken cancellationToken)
    {
        if (command.QuantityTolerancePercent < 0m)
        {
            return Result<ReconcileOwnTransfersResponse>.Failure(
                "ToleranceInvalid",
                "Quantity tolerance percent cannot be negative.");
        }

        if (command.TimeWindowHours <= 0)
        {
            return Result<ReconcileOwnTransfersResponse>.Failure(
                "TimeWindowInvalid",
                "Time window hours must be greater than zero.");
        }

        var candidates = await transactions.ListOwnTransferLegCandidatesAsync(command.OwnerId, cancellationToken);
        var existingMatches = await transferMatches.ListByOwnerAsync(command.OwnerId, cancellationToken);
        var acceptedMatches = existingMatches
            .Where(match => match.Status == TransferMatchStatus.Accepted)
            .ToList();
        var blockedTransactionIds = BuildBlockedTransactionIds(acceptedMatches);
        var blockedPairs = BuildBlockedPairs(existingMatches);

        var outgoingLegs = candidates
            .Where(leg =>
                leg.Direction == LegDirection.Out
                && leg.TransactionType == TransactionType.Withdrawal
                && !blockedTransactionIds.Contains(leg.TransactionId))
            .ToList();

        var incomingLegs = candidates
            .Where(leg =>
                leg.Direction == LegDirection.In
                && leg.TransactionType == TransactionType.Deposit
                && !blockedTransactionIds.Contains(leg.TransactionId))
            .ToList();

        var pairs = OwnTransferMatcher.FindPairs(
            outgoingLegs,
            incomingLegs,
            command.QuantityTolerancePercent,
            TimeSpan.FromHours(command.TimeWindowHours),
            blockedPairs);

        if (pairs.Count == 0)
        {
            return Result<ReconcileOwnTransfersResponse>.Success(
                new ReconcileOwnTransfersResponse(
                    SuggestionsCreated: 0,
                    HighConfidenceSuggestedCount: 0,
                    NeedsReviewCount: 0,
                    outgoingLegs.Count,
                    incomingLegs.Count,
                    outgoingLegs.Count,
                    incomingLegs.Count));
        }

        var createdMatches = pairs
            .Select(pair => OwnTransferMatcher.CreateSuggestedMatch(command.OwnerId, pair))
            .ToList();

        await transferMatches.AddRangeAsync(createdMatches, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var matchedOutgoing = pairs.Select(pair => pair.Outgoing.LegId).ToHashSet();
        var matchedIncoming = pairs.Select(pair => pair.Incoming.LegId).ToHashSet();
        var needsReview = createdMatches.Count(match => match.Status == TransferMatchStatus.NeedsReview);
        var highConfidence = createdMatches.Count - needsReview;

        return Result<ReconcileOwnTransfersResponse>.Success(
            new ReconcileOwnTransfersResponse(
                createdMatches.Count,
                highConfidence,
                needsReview,
                outgoingLegs.Count,
                incomingLegs.Count,
                outgoingLegs.Count - matchedOutgoing.Count,
                incomingLegs.Count - matchedIncoming.Count));
    }

    private static HashSet<(Guid OutgoingTransactionId, Guid IncomingTransactionId)> BuildBlockedPairs(
        IReadOnlyList<TransferMatch> existingMatches)
    {
        var blocked = new HashSet<(Guid, Guid)>();
        foreach (var match in existingMatches)
        {
            if (match.Status is TransferMatchStatus.Rejected
                or TransferMatchStatus.Accepted
                or TransferMatchStatus.Suggested
                or TransferMatchStatus.NeedsReview)
            {
                blocked.Add((match.OutgoingTransactionId, match.IncomingTransactionId));
            }
        }

        return blocked;
    }

    private static HashSet<Guid> BuildBlockedTransactionIds(IReadOnlyList<TransferMatch> acceptedMatches)
    {
        var blocked = new HashSet<Guid>();
        foreach (var match in acceptedMatches)
        {
            blocked.Add(match.OutgoingTransactionId);
            blocked.Add(match.IncomingTransactionId);
        }

        return blocked;
    }
}

public sealed class ListTransactionsHandler(
    ITransactionRepository transactions,
    IAssetRepository assets,
    IWalletRepository wallets,
    IImportBatchRepository importBatches)
{
    public async Task<Result<IReadOnlyList<TransactionSummaryResponse>>> HandleAsync(
        ListTransactionsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var items = await transactions.ListByOwnerAsync(query.OwnerId, cancellationToken);
        var assetList = await assets.ListAsync(cancellationToken);
        var assetSymbols = assetList.ToDictionary(asset => asset.Id, asset => asset.Symbol);
        var walletsById = (await wallets.ListByOwnerAsync(query.OwnerId, cancellationToken))
            .ToDictionary(wallet => wallet.Id);
        var batchesById = await LoadImportBatchesAsync(query.OwnerId, items, cancellationToken);
        var policy = TaxCustodyClassificationPolicy.Default;

        return Result<IReadOnlyList<TransactionSummaryResponse>>.Success(
            items
                .Select(transaction =>
                {
                    ImportBatch? batch = null;
                    if (transaction.ImportBatchId is Guid batchId)
                    {
                        batchesById.TryGetValue(batchId, out batch);
                    }

                    var classification = TransactionTaxCustodyResolver.Classify(
                        transaction,
                        walletsById,
                        batchesById,
                        policy);
                    var originLabel = TransactionImportOriginLabels.Resolve(transaction, batch);
                    return TransactionMapper.ToSummary(transaction, assetSymbols, classification, originLabel);
                })
                .OrderByDescending(item => item.OccurredAt)
                .ToList());
    }

    private async Task<Dictionary<Guid, ImportBatch>> LoadImportBatchesAsync(
        Guid ownerId,
        IReadOnlyList<Transaction> items,
        CancellationToken cancellationToken)
    {
        var batchIds = items
            .Where(transaction => transaction.ImportBatchId is not null)
            .Select(transaction => transaction.ImportBatchId!.Value)
            .Distinct();

        var result = new Dictionary<Guid, ImportBatch>();
        foreach (var batchId in batchIds)
        {
            var batch = await importBatches.GetByIdForOwnerAsync(batchId, ownerId, cancellationToken);
            if (batch is not null)
            {
                result[batchId] = batch;
            }
        }

        return result;
    }
}