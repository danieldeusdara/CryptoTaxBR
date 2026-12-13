using CryptoTaxBR.Domain.Accounting;
using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Accounting;

public sealed class WeightedAverageAccountingEngineResult
{
    public required AccountingCalculationRun Run { get; init; }

    public required IReadOnlyList<AcquisitionLot> Lots { get; init; }

    public required IReadOnlyList<Disposal> Disposals { get; init; }

    public required IReadOnlyList<LotAllocation> Allocations { get; init; }

    public required IReadOnlyList<RealizedGainLoss> GainLosses { get; init; }

    public int SkippedOwnTransferCount { get; init; }

    public int IncompleteDisposalCount { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed class WeightedAverageAccountingEngine
{
    public WeightedAverageAccountingEngineResult Calculate(
        Guid ownerId,
        Guid calculationRunId,
        IReadOnlyList<Transaction> transactions,
        IReadOnlyDictionary<Guid, Asset> assetsById,
        DateTimeOffset? periodStart,
        DateTimeOffset? periodEnd,
        DateTimeOffset calculatedAt)
    {
        var run = AccountingCalculationRun.Create(
            calculationRunId,
            ownerId,
            AccountingPolicyVersions.WeightedAverageV1,
            periodStart,
            periodEnd,
            calculatedAt);

        var pools = new Dictionary<Guid, AcquisitionLot>();
        var lots = new List<AcquisitionLot>();
        var disposals = new List<Disposal>();
        var allocations = new List<LotAllocation>();
        var gainLosses = new List<RealizedGainLoss>();
        var warnings = new List<string>();
        var skippedOwnTransfer = 0;
        var incompleteDisposals = 0;

        var ordered = transactions
            .OrderBy(transaction => transaction.OccurredAt)
            .ThenBy(transaction => transaction.IngestedAt)
            .ThenBy(transaction => transaction.Id)
            .ToList();

        foreach (var transaction in ordered)
        {
            if (OwnTransferAccountingRules.SkipsDisposal(transaction))
            {
                skippedOwnTransfer++;
                continue;
            }

            switch (transaction.TransactionType)
            {
                case TransactionType.Trade:
                    ProcessTrade(
                        transaction,
                        assetsById,
                        run,
                        pools,
                        lots,
                        disposals,
                        allocations,
                        gainLosses,
                        calculatedAt,
                        ref incompleteDisposals,
                        warnings);
                    break;
                case TransactionType.Fee:
                    ProcessFee(
                        transaction,
                        assetsById,
                        run,
                        pools,
                        lots,
                        disposals,
                        allocations,
                        gainLosses,
                        calculatedAt,
                        ref incompleteDisposals,
                        warnings);
                    break;
                case TransactionType.Deposit:
                    warnings.Add(FormatOnChainDataGapWarning(
                        transaction,
                        "entrada on-chain ignorada na contabilidade: custo de aquisição em BRL desconhecido. Informe preço/custo ou classifique como transferência própria."));
                    break;
                case TransactionType.Withdrawal:
                    warnings.Add(FormatOnChainDataGapWarning(
                        transaction,
                        "saída on-chain ignorada na contabilidade: não é OwnTransfer e não há valor de alienação em BRL. Revise classificação ou informe proceeds."));
                    break;
                default:
                    warnings.Add(FormatOnChainDataGapWarning(
                        transaction,
                        $"tipo {transaction.TransactionType} ignorado na contabilidade."));
                    break;
            }
        }

        var totalResult = SumGainLossesForPeriod(gainLosses, periodStart, periodEnd);
        var runStatus = incompleteDisposals > 0
            ? DisposalCalculationStatus.NeedsReview
            : DisposalCalculationStatus.Complete;
        run.SetSummary(disposals.Count, totalResult, runStatus);

        return new WeightedAverageAccountingEngineResult
        {
            Run = run,
            Lots = lots,
            Disposals = disposals,
            Allocations = allocations,
            GainLosses = gainLosses,
            SkippedOwnTransferCount = skippedOwnTransfer,
            IncompleteDisposalCount = incompleteDisposals,
            Warnings = warnings,
        };
    }

    private static void ProcessTrade(
        Transaction transaction,
        IReadOnlyDictionary<Guid, Asset> assetsById,
        AccountingCalculationRun run,
        Dictionary<Guid, AcquisitionLot> pools,
        List<AcquisitionLot> lots,
        List<Disposal> disposals,
        List<LotAllocation> allocations,
        List<RealizedGainLoss> gainLosses,
        DateTimeOffset calculatedAt,
        ref int incompleteDisposals,
        List<string> warnings)
    {
        var fiatOut = SumLegs(transaction, LegDirection.Out, assetsById, AssetType.Fiat);
        var fiatIn = SumLegs(transaction, LegDirection.In, assetsById, AssetType.Fiat);
        var cryptoIn = ListCryptoLegs(transaction, LegDirection.In, assetsById);
        var cryptoOut = ListCryptoLegs(transaction, LegDirection.Out, assetsById);
        var isPureCryptoSwap = cryptoIn.Count > 0
                               && cryptoOut.Count > 0
                               && fiatOut == 0m
                               && fiatIn == 0m;
        var swapTotalProceedsBrl = isPureCryptoSwap
            ? ResolveSwapTotalProceedsBrl(cryptoOut, cryptoIn)
            : null;

        if (cryptoIn.Count > 0 && fiatOut > 0m)
        {
            AllocateAcquisitionCost(cryptoIn, fiatOut, transaction, run, pools, lots, calculatedAt);
        }
        else if (isPureCryptoSwap && swapTotalProceedsBrl.HasValue)
        {
            AllocateAcquisitionCost(
                cryptoIn,
                swapTotalProceedsBrl.Value,
                transaction,
                run,
                pools,
                lots,
                calculatedAt);
        }
        else if (cryptoIn.Count > 0 && fiatOut == 0m)
        {
            if (isPureCryptoSwap)
            {
                warnings.Add(FormatOnChainDataGapWarning(
                    transaction,
                    "swap/DeFi sem valor em BRL: alienação incompleta e custo de aquisição do ativo recebido não definido."));
            }
            else
            {
                warnings.Add(FormatOnChainDataGapWarning(
                    transaction,
                    "compra sem custo em BRL: informe o preço de aquisição para compor o custo médio."));
            }
        }

        foreach (var leg in cryptoOut)
        {
            var proceeds = fiatIn > 0m
                ? AllocateProceedsForLeg(leg, cryptoOut, fiatIn)
                : isPureCryptoSwap && swapTotalProceedsBrl.HasValue
                    ? AllocateProceedsForLeg(leg, cryptoOut, swapTotalProceedsBrl.Value)
                    : null;
            var proceedsStatus = proceeds.HasValue ? ProceedsStatus.Known : ProceedsStatus.Unknown;
            var calculationStatus = proceeds.HasValue
                ? DisposalCalculationStatus.Complete
                : DisposalCalculationStatus.Incomplete;

            if (!proceeds.HasValue)
            {
                incompleteDisposals++;
                if (!isPureCryptoSwap)
                {
                    warnings.Add(FormatOnChainDataGapWarning(
                        transaction,
                        "alienação sem valor em BRL (proceeds): informe o preço de venda ou o valor recebido."));
                }
            }

            RecordDisposal(
                transaction,
                leg,
                proceeds,
                proceedsStatus,
                calculationStatus,
                run,
                pools,
                lots,
                disposals,
                allocations,
                gainLosses,
                calculatedAt,
                warnings,
                ref incompleteDisposals);
        }
    }

    private static void ProcessFee(
        Transaction transaction,
        IReadOnlyDictionary<Guid, Asset> assetsById,
        AccountingCalculationRun run,
        Dictionary<Guid, AcquisitionLot> pools,
        List<AcquisitionLot> lots,
        List<Disposal> disposals,
        List<LotAllocation> allocations,
        List<RealizedGainLoss> gainLosses,
        DateTimeOffset calculatedAt,
        ref int incompleteDisposals,
        List<string> warnings)
    {
        foreach (var leg in transaction.Legs.Where(item => item.Direction == LegDirection.Out))
        {
            if (IsFiat(leg.AssetId, assetsById))
            {
                continue;
            }

            incompleteDisposals++;
            warnings.Add(FormatOnChainDataGapWarning(
                transaction,
                "taxa on-chain tratada como alienação com proceeds zero (perda integral do custo alocado)."));
            RecordDisposal(
                transaction,
                leg,
                proceedsBrl: 0m,
                ProceedsStatus.Known,
                DisposalCalculationStatus.Complete,
                run,
                pools,
                lots,
                disposals,
                allocations,
                gainLosses,
                calculatedAt,
                warnings,
                ref incompleteDisposals);
        }
    }

    private static void AllocateAcquisitionCost(
        IReadOnlyList<TransactionLeg> cryptoInLegs,
        decimal totalCostBrl,
        Transaction transaction,
        AccountingCalculationRun run,
        Dictionary<Guid, AcquisitionLot> pools,
        List<AcquisitionLot> lots,
        DateTimeOffset calculatedAt)
    {
        var totalQuantity = cryptoInLegs.Sum(leg => leg.Quantity);
        if (totalQuantity <= 0m)
        {
            return;
        }

        foreach (var leg in cryptoInLegs)
        {
            var share = totalCostBrl * (leg.Quantity / totalQuantity);
            var pool = GetOrCreatePool(leg.AssetId, transaction, run, pools, lots, calculatedAt);
            pool.ApplyAcquisition(leg.Quantity, share, transaction.OccurredAt);
        }
    }

    private static decimal? ResolveSwapTotalProceedsBrl(
        IReadOnlyList<TransactionLeg> cryptoOut,
        IReadOnlyList<TransactionLeg> cryptoIn)
    {
        var fromOut = TrySumLegValuesBrl(cryptoOut);
        if (fromOut.HasValue)
        {
            return fromOut;
        }

        return TrySumLegValuesBrl(cryptoIn);
    }

    private static decimal? TrySumLegValuesBrl(IReadOnlyList<TransactionLeg> legs)
    {
        if (legs.Count == 0)
        {
            return null;
        }

        decimal sum = 0m;
        foreach (var leg in legs)
        {
            if (leg.ValueBrl is not > 0m)
            {
                return null;
            }

            sum += leg.ValueBrl.Value;
        }

        return sum;
    }

    private static decimal? AllocateProceedsForLeg(
        TransactionLeg leg,
        IReadOnlyList<TransactionLeg> cryptoOutLegs,
        decimal totalProceedsBrl)
    {
        if (totalProceedsBrl <= 0m)
        {
            return null;
        }

        var totalCryptoOut = cryptoOutLegs.Sum(item => item.Quantity);
        if (totalCryptoOut <= 0m)
        {
            return null;
        }

        return totalProceedsBrl * (leg.Quantity / totalCryptoOut);
    }

    private static void RecordDisposal(
        Transaction transaction,
        TransactionLeg leg,
        decimal? proceedsBrl,
        ProceedsStatus proceedsStatus,
        DisposalCalculationStatus calculationStatus,
        AccountingCalculationRun run,
        Dictionary<Guid, AcquisitionLot> pools,
        List<AcquisitionLot> lots,
        List<Disposal> disposals,
        List<LotAllocation> allocations,
        List<RealizedGainLoss> gainLosses,
        DateTimeOffset calculatedAt,
        List<string> warnings,
        ref int incompleteDisposals)
    {
        var pool = GetOrCreatePool(leg.AssetId, transaction, run, pools, lots, calculatedAt);
        decimal costAllocated;
        try
        {
            costAllocated = pool.AllocateDisposalCost(leg.Quantity);
        }
        catch (Domain.Common.DomainException)
        {
            incompleteDisposals++;
            warnings.Add(
                $"Transaction {transaction.Id}: insufficient inventory for disposal of asset {leg.AssetId}.");
            return;
        }

        var disposal = Disposal.Create(
            Guid.NewGuid(),
            transaction.OwnerId,
            run.Id,
            transaction.Id,
            leg.AssetId,
            leg.Quantity,
            proceedsBrl,
            proceedsStatus,
            transaction.OccurredAt,
            AccountingPolicyVersions.WeightedAverageV1,
            calculationStatus);

        var allocation = LotAllocation.Create(
            Guid.NewGuid(),
            disposal.Id,
            pool.Id,
            leg.Quantity,
            costAllocated,
            AllocationMethod.WeightedAverage,
            calculatedAt);

        var gainLoss = RealizedGainLoss.FromDisposal(
            Guid.NewGuid(),
            transaction.OwnerId,
            run.Id,
            disposal,
            allocation,
            calculatedAt);

        disposals.Add(disposal);
        allocations.Add(allocation);
        gainLosses.Add(gainLoss);
    }

    private static AcquisitionLot GetOrCreatePool(
        Guid assetId,
        Transaction transaction,
        AccountingCalculationRun run,
        Dictionary<Guid, AcquisitionLot> pools,
        List<AcquisitionLot> lots,
        DateTimeOffset createdAt)
    {
        if (pools.TryGetValue(assetId, out var existing))
        {
            return existing;
        }

        var lot = AcquisitionLot.OpenPool(
            Guid.NewGuid(),
            transaction.OwnerId,
            assetId,
            run.Id,
            transaction.Id,
            transaction.OccurredAt,
            AccountingPolicyVersions.WeightedAverageV1,
            createdAt);

        pools.Add(assetId, lot);
        lots.Add(lot);
        return lot;
    }

    private static decimal SumLegs(
        Transaction transaction,
        LegDirection direction,
        IReadOnlyDictionary<Guid, Asset> assetsById,
        AssetType assetType) =>
        transaction.Legs
            .Where(leg => leg.Direction == direction && IsAssetType(leg.AssetId, assetsById, assetType))
            .Sum(leg => leg.Quantity);

    private static List<TransactionLeg> ListCryptoLegs(
        Transaction transaction,
        LegDirection direction,
        IReadOnlyDictionary<Guid, Asset> assetsById) =>
        transaction.Legs
            .Where(leg => leg.Direction == direction && !IsFiat(leg.AssetId, assetsById))
            .ToList();

    private static bool IsFiat(Guid assetId, IReadOnlyDictionary<Guid, Asset> assetsById) =>
        IsAssetType(assetId, assetsById, AssetType.Fiat);

    private static bool IsAssetType(
        Guid assetId,
        IReadOnlyDictionary<Guid, Asset> assetsById,
        AssetType assetType) =>
        assetsById.TryGetValue(assetId, out var asset) && asset.AssetType == assetType;

    private static string FormatOnChainDataGapWarning(Transaction transaction, string message)
    {
        if (transaction.NetworkId is not null)
        {
            var hash = string.IsNullOrWhiteSpace(transaction.TransactionHash)
                ? transaction.Id.ToString()
                : transaction.TransactionHash;
            return $"On-chain ({hash}): {message}";
        }

        return $"Transação {transaction.Id}: {message}";
    }

    private static decimal SumGainLossesForPeriod(
        IReadOnlyList<RealizedGainLoss> gainLosses,
        DateTimeOffset? periodStart,
        DateTimeOffset? periodEnd)
    {
        IEnumerable<RealizedGainLoss> query = gainLosses;
        if (periodStart is not null)
        {
            query = query.Where(item => item.EffectiveAt >= periodStart);
        }

        if (periodEnd is not null)
        {
            query = query.Where(item => item.EffectiveAt <= periodEnd);
        }

        return query.Sum(item => item.RealizedResultBrl);
    }
}