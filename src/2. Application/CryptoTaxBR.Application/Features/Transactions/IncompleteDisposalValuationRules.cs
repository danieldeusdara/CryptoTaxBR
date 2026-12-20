using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Transactions;

internal static class IncompleteDisposalValuationRules
{
    public static bool IsPureCryptoSwap(
        Transaction transaction,
        IReadOnlyDictionary<Guid, Asset> assetsById)
    {
        var fiatOut = SumLegQuantity(transaction, LegDirection.Out, assetsById, AssetType.Fiat);
        var fiatIn = SumLegQuantity(transaction, LegDirection.In, assetsById, AssetType.Fiat);
        var cryptoInCount = CountCryptoLegs(transaction, LegDirection.In, assetsById);
        var cryptoOutCount = CountCryptoLegs(transaction, LegDirection.Out, assetsById);

        return cryptoInCount > 0
               && cryptoOutCount > 0
               && fiatOut == 0m
               && fiatIn == 0m;
    }

    public static IEnumerable<TransactionLeg> EnumerateLegsNeedingManualValueBrl(
        Transaction transaction,
        IReadOnlyDictionary<Guid, Asset> assetsById)
    {
        if (transaction.IsOwnTransfer)
        {
            yield break;
        }

        var isSwap = IsPureCryptoSwap(transaction, assetsById);
        foreach (var leg in transaction.Legs)
        {
            if (IsFiat(leg.AssetId, assetsById))
            {
                continue;
            }

            if (leg.ValueBrl is > 0m)
            {
                continue;
            }

            if (leg.Direction == LegDirection.Out)
            {
                yield return leg;
            }
            else if (isSwap && leg.Direction == LegDirection.In)
            {
                yield return leg;
            }
        }
    }

    private static decimal SumLegQuantity(
        Transaction transaction,
        LegDirection direction,
        IReadOnlyDictionary<Guid, Asset> assetsById,
        AssetType assetType) =>
        transaction.Legs
            .Where(leg => leg.Direction == direction && IsAssetType(leg.AssetId, assetsById, assetType))
            .Sum(leg => leg.Quantity);

    private static int CountCryptoLegs(
        Transaction transaction,
        LegDirection direction,
        IReadOnlyDictionary<Guid, Asset> assetsById) =>
        transaction.Legs.Count(leg => leg.Direction == direction && !IsFiat(leg.AssetId, assetsById));

    private static bool IsFiat(Guid assetId, IReadOnlyDictionary<Guid, Asset> assetsById) =>
        IsAssetType(assetId, assetsById, AssetType.Fiat);

    private static bool IsAssetType(
        Guid assetId,
        IReadOnlyDictionary<Guid, Asset> assetsById,
        AssetType assetType) =>
        assetsById.TryGetValue(assetId, out var asset) && asset.AssetType == assetType;
}