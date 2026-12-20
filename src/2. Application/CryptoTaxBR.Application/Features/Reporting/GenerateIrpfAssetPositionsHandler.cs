using System.Globalization;
using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Application.Features.Accounting;
using CryptoTaxBR.Application.Features.Tax;
using CryptoTaxBR.Domain.Accounting;
using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Reporting.Irpf;
using CryptoTaxBR.Domain.Transactions;
using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Application.Features.Reporting;

public sealed class GenerateIrpfAssetPositionsHandler(
    IOwnerProfileRepository owners,
    ITransactionRepository transactions,
    IAssetRepository assets,
    IWalletRepository wallets,
    IImportBatchRepository importBatches,
    TimeProvider timeProvider)
{
    private const decimal QuantityTolerance = 0.00000001m;
    private readonly WeightedAverageAccountingEngine _engine = new();
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public Task<Result<GenerateIrpfAssetPositionsResponse>> HandleAsync(
        GenerateIrpfAssetPositionsCommand command,
        CancellationToken cancellationToken) =>
        Result<GenerateIrpfAssetPositionsResponse>.CatchDomainAsync(
            () => HandleCoreAsync(command, cancellationToken));

    private async Task<Result<GenerateIrpfAssetPositionsResponse>> HandleCoreAsync(
        GenerateIrpfAssetPositionsCommand command,
        CancellationToken cancellationToken)
    {
        if (command.Year < 2009 || command.Year > 2100)
        {
            return Result<GenerateIrpfAssetPositionsResponse>.Failure(
                "YearInvalid",
                "Informe um ano fiscal válido.");
        }

        if (!await owners.ExistsAsync(command.OwnerId, cancellationToken))
        {
            return Result<GenerateIrpfAssetPositionsResponse>.Failure(
                "OwnerNotFound",
                "Titular não encontrado.");
        }

        var referenceDate = BrazilReportingCalendar.GetYearEndReferenceDate(command.Year);
        var periodEnd = BrazilReportingCalendar.GetReferenceDateEndInstant(referenceDate);

        var allTransactions = await transactions.ListByOwnerAsync(command.OwnerId, cancellationToken);
        var transactionsUntilReference = allTransactions
            .Where(transaction =>
                BrazilReportingCalendar.IsOnOrBeforeReferenceDate(transaction.OccurredAt, referenceDate))
            .ToList();

        var assetList = await assets.ListAsync(cancellationToken);
        var assetsById = assetList.ToDictionary(asset => asset.Id);
        var cryptoAssetsById = assetList
            .Where(asset => asset.AssetType != AssetType.Fiat)
            .ToDictionary(asset => asset.Id);

        var walletList = await wallets.ListByOwnerAsync(command.OwnerId, cancellationToken);
        var walletsById = walletList.ToDictionary(wallet => wallet.Id);

        var batchIds = transactionsUntilReference
            .Where(transaction => transaction.ImportBatchId is not null)
            .Select(transaction => transaction.ImportBatchId!.Value)
            .Distinct()
            .ToList();
        var batchesById = await LoadImportBatchesAsync(command.OwnerId, batchIds, cancellationToken);

        var ordered = transactionsUntilReference
            .OrderBy(transaction => transaction.OccurredAt)
            .ThenBy(transaction => transaction.IngestedAt)
            .ThenBy(transaction => transaction.Id)
            .ToList();

        var ledger = new IrpfWalletQuantityLedger();
        ledger.ApplyTransactions(ordered, assetsById);

        var now = timeProvider.GetUtcNow();
        var engineResult = _engine.Calculate(
            command.OwnerId,
            Guid.NewGuid(),
            transactionsUntilReference,
            assetsById,
            periodStart: null,
            periodEnd,
            now);

        var openLots = engineResult.Lots
            .Where(lot => lot.QuantityRemaining > 0m && cryptoAssetsById.ContainsKey(lot.AssetId))
            .OrderBy(lot => cryptoAssetsById[lot.AssetId].Symbol, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var positions = new List<IrpfAssetPosition>();
        foreach (var lot in openLots)
        {
            var asset = cryptoAssetsById[lot.AssetId];
            var averageCost = lot.AverageUnitCostBrl;
            var walletSplits = ledger.GetPositiveBalances(lot.AssetId);
            var ledgerTotal = ledger.GetTotalForAsset(lot.AssetId);
            var useWalletSplit = walletSplits.Count > 0
                                 && Math.Abs(ledgerTotal - lot.QuantityRemaining) <= QuantityTolerance;

            if (useWalletSplit)
            {
                foreach (var (walletId, quantity) in walletSplits)
                {
                    if (quantity <= 0m)
                    {
                        continue;
                    }

                    var wallet = ResolveWallet(walletId, walletsById);
                    var metadata = IrpfPositionCustodyMetadataResolver.Resolve(
                        wallet,
                        ResolveDominantImportOrigin(walletId, lot.AssetId, ordered, batchesById, assetsById));

                    positions.Add(IrpfAssetPosition.Create(
                        asset,
                        walletId,
                        ResolveWalletLabel(wallet, walletId),
                        metadata.CountryLocation,
                        metadata.IsSelfCustodian,
                        quantity,
                        averageCost,
                        referenceDate));
                }
            }
            else
            {
                var metadata = IrpfPositionCustodyMetadataResolver.Resolve(
                    wallet: null,
                    ResolveDominantImportOrigin(null, lot.AssetId, ordered, batchesById, assetsById));

                positions.Add(IrpfAssetPosition.Create(
                    asset,
                    walletId: null,
                    "consolidado",
                    metadata.CountryLocation,
                    metadata.IsSelfCustodian,
                    lot.QuantityRemaining,
                    averageCost,
                    referenceDate));
            }
        }

        var generatedAt = timeProvider.GetUtcNow();
        var lineResponses = positions
            .Select(position => ToLineResponse(position, cryptoAssetsById[position.AssetId].Symbol))
            .ToList();
        var totalAcquisition = lineResponses.Sum(line => line.TotalAcquisitionValueBrl);
        var preview = BuildPreview(command.Year, referenceDate, lineResponses, totalAcquisition);

        var warnings = engineResult.Warnings.Take(30).ToList();
        var jsonFile = IrpfAssetPositionExport.ToJsonFile(
            command.Year,
            referenceDate,
            generatedAt,
            totalAcquisition,
            lineResponses,
            warnings);

        return Result<GenerateIrpfAssetPositionsResponse>.Success(
            new GenerateIrpfAssetPositionsResponse(
                command.Year,
                referenceDate,
                generatedAt,
                totalAcquisition,
                lineResponses,
                preview,
                warnings,
                jsonFile));
    }

    private static IrpfAssetPositionLineResponse ToLineResponse(IrpfAssetPosition position, string assetSymbol)
    {
        return new IrpfAssetPositionLineResponse(
            position.AssetId,
            position.WalletId,
            assetSymbol,
            (int)position.GoodCode,
            IrpfAssetGoodCodeRules.ToPortugueseLabel(position.GoodCode),
            position.Discrimination,
            position.CountryLocation,
            position.IsSelfCustodian,
            position.QuantityOnReferenceDate,
            position.AverageAcquisitionCostBrl,
            position.TotalAcquisitionValueBrl);
    }

    private static IReadOnlyList<FiscalDocumentPreviewLine> BuildPreview(
        int year,
        DateOnly referenceDate,
        IReadOnlyList<IrpfAssetPositionLineResponse> lines,
        decimal totalAcquisition)
    {
        var dateLabel = referenceDate.ToString("dd/MM/yyyy", PtBr);
        return
        [
            new FiscalDocumentPreviewLine("Ano-calendário", year.ToString(PtBr)),
            new FiscalDocumentPreviewLine("Data de referência (posição)", dateLabel),
            new FiscalDocumentPreviewLine("Linhas de bens (cripto)", lines.Count.ToString(PtBr)),
            new FiscalDocumentPreviewLine("Valor total de aquisição (R$)", totalAcquisition.ToString("N2", PtBr)),
            new FiscalDocumentPreviewLine(
                "Observação",
                "Prévia para declaração de bens; não substitui o arquivo oficial do IRPF."),
        ];
    }

    private static Wallet? ResolveWallet(Guid? walletId, IReadOnlyDictionary<Guid, Wallet> walletsById)
    {
        if (walletId is Guid id && walletsById.TryGetValue(id, out var wallet))
        {
            return wallet;
        }

        return null;
    }

    private static string ResolveWalletLabel(Wallet? wallet, Guid? walletId) =>
        wallet?.Name ?? (walletId is null ? "sem carteira" : "carteira desconhecida");

    private static string? ResolveDominantImportOrigin(
        Guid? walletId,
        Guid assetId,
        IReadOnlyList<Transaction> ordered,
        IReadOnlyDictionary<Guid, ImportBatch> batchesById,
        IReadOnlyDictionary<Guid, Asset> assetsById)
    {
        string? latest = null;
        DateTimeOffset? latestAt = null;

        foreach (var transaction in ordered)
        {
            if (walletId is Guid filterWallet && transaction.AccountId != filterWallet)
            {
                continue;
            }

            if (!TransactionTouchesAsset(transaction, assetId, assetsById))
            {
                continue;
            }

            ImportBatch? batch = null;
            if (transaction.ImportBatchId is Guid batchId)
            {
                batchesById.TryGetValue(batchId, out batch);
            }

            var origin = TransactionImportOriginLabels.Resolve(transaction, batch);
            if (latestAt is null || transaction.OccurredAt >= latestAt)
            {
                latestAt = transaction.OccurredAt;
                latest = origin;
            }
        }

        return latest;
    }

    private static bool TransactionTouchesAsset(
        Transaction transaction,
        Guid assetId,
        IReadOnlyDictionary<Guid, Asset> assetsById) =>
        transaction.Legs.Any(leg =>
            leg.AssetId == assetId && !IsFiat(leg.AssetId, assetsById));

    private static bool IsFiat(Guid assetId, IReadOnlyDictionary<Guid, Asset> assetsById) =>
        assetsById.TryGetValue(assetId, out var asset) && asset.AssetType == AssetType.Fiat;

    private async Task<Dictionary<Guid, ImportBatch>> LoadImportBatchesAsync(
        Guid ownerId,
        IReadOnlyList<Guid> batchIds,
        CancellationToken cancellationToken)
    {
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