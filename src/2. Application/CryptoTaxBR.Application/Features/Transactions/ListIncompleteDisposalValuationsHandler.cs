using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Application.Features.Accounting;
using CryptoTaxBR.Domain.Accounting;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Transactions;

public sealed class ListIncompleteDisposalValuationsHandler(
    ITransactionRepository transactions,
    IAssetRepository assets,
    TimeProvider timeProvider)
{
    private readonly WeightedAverageAccountingEngine _accountingEngine = new();

    public async Task<Result<IReadOnlyList<IncompleteDisposalValuationResponse>>> HandleAsync(
        ListIncompleteDisposalValuationsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var transactionList = await transactions.ListByOwnerAsync(query.OwnerId, cancellationToken);
        var assetList = await assets.ListAsync(cancellationToken);
        var assetsById = assetList.ToDictionary(asset => asset.Id);
        var symbolByAssetId = assetList.ToDictionary(asset => asset.Id, asset => asset.Symbol);

        var incompleteTransactionIds = FindIncompleteDisposalTransactionIds(
            query.OwnerId,
            transactionList,
            assetsById);

        var responses = transactionList
            .Where(transaction => incompleteTransactionIds.Contains(transaction.Id))
            .OrderByDescending(transaction => transaction.OccurredAt)
            .Select(transaction =>
            {
                var legs = IncompleteDisposalValuationRules
                    .EnumerateLegsNeedingManualValueBrl(transaction, assetsById)
                    .Select(leg => new IncompleteDisposalValuationLegResponse(
                        leg.Id,
                        symbolByAssetId.TryGetValue(leg.AssetId, out var symbol) ? symbol : "desconhecido",
                        leg.Direction.ToString(),
                        leg.Quantity,
                        leg.ValueBrl))
                    .ToList();

                return new IncompleteDisposalValuationResponse(
                    transaction.Id,
                    transaction.OccurredAt,
                    transaction.TransactionType.ToString(),
                    transaction.Description,
                    legs);
            })
            .Where(item => item.LegsNeedingValue.Count > 0)
            .ToList();

        return Result<IReadOnlyList<IncompleteDisposalValuationResponse>>.Success(responses);
    }

    private HashSet<Guid> FindIncompleteDisposalTransactionIds(
        Guid ownerId,
        IReadOnlyList<Transaction> transactionList,
        IReadOnlyDictionary<Guid, Domain.Assets.Asset> assetsById)
    {
        var engineResult = _accountingEngine.Calculate(
            ownerId,
            Guid.NewGuid(),
            transactionList,
            assetsById,
            periodStart: null,
            periodEnd: null,
            timeProvider.GetUtcNow());

        return engineResult.Disposals
            .Where(disposal => disposal.CalculationStatus == DisposalCalculationStatus.Incomplete)
            .Select(disposal => disposal.TransactionId)
            .ToHashSet();
    }
}