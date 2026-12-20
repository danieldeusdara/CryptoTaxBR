using CryptoTaxBR.Application.Abstractions.MarketData;
using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Application.Features.Accounting;
using CryptoTaxBR.Application.Features.Reporting;
using CryptoTaxBR.Domain.Accounting;
using CryptoTaxBR.Domain.Assets;

namespace CryptoTaxBR.Application.Features.Portfolio;

public sealed class GetCurrentPortfolioHandler(
    IOwnerProfileRepository owners,
    ITransactionRepository transactions,
    IAssetRepository assets,
    IMarketPriceProvider marketPrices,
    TimeProvider timeProvider)
{
    private const decimal QuantityTolerance = 0.00000001m;
    private readonly WeightedAverageAccountingEngine _engine = new();

    public Task<Result<GetCurrentPortfolioResponse>> HandleAsync(
        GetCurrentPortfolioQuery query,
        CancellationToken cancellationToken) =>
        Result<GetCurrentPortfolioResponse>.CatchDomainAsync(
            () => HandleCoreAsync(query, cancellationToken));

    private async Task<Result<GetCurrentPortfolioResponse>> HandleCoreAsync(
        GetCurrentPortfolioQuery query,
        CancellationToken cancellationToken)
    {
        if (!await owners.ExistsAsync(query.OwnerId, cancellationToken))
        {
            return Result<GetCurrentPortfolioResponse>.Failure(
                "OwnerNotFound",
                "Titular não encontrado.");
        }

        var transactionList = await transactions.ListByOwnerAsync(query.OwnerId, cancellationToken);
        var assetList = await assets.ListAsync(cancellationToken);
        var assetsById = assetList.ToDictionary(asset => asset.Id);
        var cryptoAssetsById = assetList
            .Where(asset => asset.AssetType != AssetType.Fiat)
            .ToDictionary(asset => asset.Id);

        var ordered = transactionList
            .OrderBy(transaction => transaction.OccurredAt)
            .ThenBy(transaction => transaction.IngestedAt)
            .ThenBy(transaction => transaction.Id)
            .ToList();

        var asOf = timeProvider.GetUtcNow();
        var engineResult = _engine.Calculate(
            query.OwnerId,
            Guid.NewGuid(),
            transactionList,
            assetsById,
            periodStart: null,
            periodEnd: null,
            asOf);

        var openLots = engineResult.Lots
            .Where(lot => lot.QuantityRemaining > 0m && cryptoAssetsById.ContainsKey(lot.AssetId))
            .OrderBy(lot => cryptoAssetsById[lot.AssetId].Symbol, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var priceRequests = openLots
            .Select(lot =>
            {
                var asset = cryptoAssetsById[lot.AssetId];
                var coinGeckoId = MarketPriceAssetMapping.ResolveCoinGeckoId(
                    asset.Symbol,
                    asset.CanonicalKey.Value);
                return new AssetMarketPriceRequest(
                    lot.AssetId,
                    asset.Symbol,
                    asset.CanonicalKey.Value,
                    coinGeckoId);
            })
            .ToList();

        var spotPrices = await marketPrices.GetSpotPricesBrlAsync(priceRequests, cancellationToken);

        var ledger = new IrpfWalletQuantityLedger();
        ledger.ApplyTransactions(ordered, assetsById);

        var warnings = engineResult.Warnings.Take(20).ToList();
        AppendLedgerMismatchWarnings(openLots, cryptoAssetsById, ledger, warnings);

        var positions = new List<PortfolioPositionLineResponse>();
        decimal totalCostBasis = 0m;
        decimal? totalMarketValue = 0m;
        decimal? totalUnrealizedAccum = 0m;
        var anyMarketValue = false;
        var anyUnrealized = false;

        foreach (var lot in openLots)
        {
            var asset = cryptoAssetsById[lot.AssetId];
            var costBasisKnown = lot.CostBasisStatus == CostBasisStatus.Known && lot.CostBasisBrl is not null;
            var costBasis = costBasisKnown ? lot.CostBasisBrl!.Value : 0m;
            if (costBasisKnown)
            {
                totalCostBasis += costBasis;
            }

            decimal? marketPrice = null;
            var priceAvailable = false;
            if (spotPrices.TryGetValue(lot.AssetId, out var quote) && quote.IsAvailable && quote.PriceBrl is not null)
            {
                marketPrice = quote.PriceBrl;
                priceAvailable = true;
            }

            decimal? marketValue = null;
            if (priceAvailable && marketPrice is not null)
            {
                marketValue = marketPrice.Value * lot.QuantityRemaining;
                totalMarketValue = (totalMarketValue ?? 0m) + marketValue.Value;
                anyMarketValue = true;
            }

            decimal? unrealized = null;
            decimal? unrealizedPercent = null;
            if (costBasisKnown && marketValue is not null)
            {
                unrealized = marketValue.Value - costBasis;
                totalUnrealizedAccum = (totalUnrealizedAccum ?? 0m) + unrealized.Value;
                anyUnrealized = true;
                if (costBasis > 0m)
                {
                    unrealizedPercent = unrealized / costBasis * 100m;
                }
            }

            positions.Add(new PortfolioPositionLineResponse(
                lot.AssetId,
                asset.Symbol,
                asset.Name,
                lot.QuantityRemaining,
                lot.AverageUnitCostBrl,
                costBasis,
                costBasisKnown,
                marketPrice,
                priceAvailable,
                marketValue,
                unrealized,
                unrealizedPercent));
        }

        return Result<GetCurrentPortfolioResponse>.Success(
            new GetCurrentPortfolioResponse(
                asOf,
                positions,
                totalCostBasis,
                anyMarketValue ? totalMarketValue : null,
                anyUnrealized ? totalUnrealizedAccum : null,
                warnings));
    }

    private static void AppendLedgerMismatchWarnings(
        IReadOnlyList<AcquisitionLot> openLots,
        IReadOnlyDictionary<Guid, Asset> cryptoAssetsById,
        IrpfWalletQuantityLedger ledger,
        List<string> warnings)
    {
        foreach (var lot in openLots)
        {
            var ledgerTotal = ledger.GetTotalForAsset(lot.AssetId);
            if (ledgerTotal <= 0m)
            {
                continue;
            }

            if (Math.Abs(ledgerTotal - lot.QuantityRemaining) > QuantityTolerance)
            {
                var symbol = cryptoAssetsById[lot.AssetId].Symbol;
                warnings.Add(
                    $"Divergência de saldo para {symbol}: contabilidade {lot.QuantityRemaining:G29}, ledger de carteiras {ledgerTotal:G29}.");
            }
        }
    }
}