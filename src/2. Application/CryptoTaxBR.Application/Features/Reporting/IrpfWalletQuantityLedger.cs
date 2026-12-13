using CryptoTaxBR.Domain.Accounting;
using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Reporting;

internal readonly record struct WalletBalanceKey(Guid AssetId, Guid? WalletId);

internal sealed class IrpfWalletQuantityLedger
{
    private readonly Dictionary<WalletBalanceKey, decimal> _balances = new();

    public void ApplyTransactions(
        IReadOnlyList<Transaction> orderedTransactions,
        IReadOnlyDictionary<Guid, Asset> assetsById)
    {
        foreach (var transaction in orderedTransactions)
        {
            if (OwnTransferAccountingRules.SkipsDisposal(transaction))
            {
                continue;
            }

            switch (transaction.TransactionType)
            {
                case TransactionType.Trade:
                    ApplyTrade(transaction, assetsById);
                    break;
                case TransactionType.Fee:
                    ApplyFee(transaction, assetsById);
                    break;
            }
        }
    }

    public IReadOnlyList<(Guid? WalletId, decimal Quantity)> GetPositiveBalances(Guid assetId)
    {
        return _balances
            .Where(pair => pair.Key.AssetId == assetId && pair.Value > 0m)
            .Select(pair => (pair.Key.WalletId, Quantity: pair.Value))
            .OrderByDescending(item => item.Quantity)
            .ToList();
    }

    public decimal GetTotalForAsset(Guid assetId) =>
        _balances
            .Where(pair => pair.Key.AssetId == assetId)
            .Sum(pair => pair.Value);

    private void ApplyTrade(
        Transaction transaction,
        IReadOnlyDictionary<Guid, Asset> assetsById)
    {
        foreach (var leg in transaction.Legs.Where(leg => leg.Direction == LegDirection.In))
        {
            if (IsFiat(leg.AssetId, assetsById))
            {
                continue;
            }

            Add(leg.AssetId, transaction.AccountId, leg.Quantity);
        }

        foreach (var leg in transaction.Legs.Where(leg => leg.Direction == LegDirection.Out))
        {
            if (IsFiat(leg.AssetId, assetsById))
            {
                continue;
            }

            Subtract(leg.AssetId, transaction.AccountId, leg.Quantity);
        }
    }

    private void ApplyFee(Transaction transaction, IReadOnlyDictionary<Guid, Asset> assetsById)
    {
        foreach (var leg in transaction.Legs.Where(item => item.Direction == LegDirection.Out))
        {
            if (IsFiat(leg.AssetId, assetsById))
            {
                continue;
            }

            Subtract(leg.AssetId, transaction.AccountId, leg.Quantity);
        }
    }

    private void Add(Guid assetId, Guid? walletId, decimal quantity)
    {
        if (quantity <= 0m)
        {
            return;
        }

        var key = new WalletBalanceKey(assetId, walletId);
        _balances[key] = _balances.GetValueOrDefault(key) + quantity;
    }

    private void Subtract(Guid assetId, Guid? walletId, decimal quantity)
    {
        if (quantity <= 0m)
        {
            return;
        }

        var key = new WalletBalanceKey(assetId, walletId);
        var current = _balances.GetValueOrDefault(key);
        _balances[key] = current - quantity;
    }

    private static bool IsFiat(Guid assetId, IReadOnlyDictionary<Guid, Asset> assetsById) =>
        assetsById.TryGetValue(assetId, out var asset) && asset.AssetType == AssetType.Fiat;
}