using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Accounting;
using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Reporting;
using CryptoTaxBR.Domain.Tax;
using CryptoTaxBR.Domain.Transactions;
using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Application.Features.Reporting;

public sealed class CalculateMonthlyTaxSummariesHandler(
    IOwnerProfileRepository owners,
    IAccountingRepository accounting,
    ITransactionRepository transactions,
    IImportBatchRepository importBatches,
    IWalletRepository wallets,
    IMonthlyTaxSummaryRepository summaries,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public Task<Result<IReadOnlyList<MonthlyTaxSummaryResponse>>> HandleAsync(
        CalculateMonthlyTaxSummariesCommand command,
        CancellationToken cancellationToken) =>
        Result<IReadOnlyList<MonthlyTaxSummaryResponse>>.CatchDomainAsync(
            () => CalculateAsync(command, cancellationToken));

    private async Task<Result<IReadOnlyList<MonthlyTaxSummaryResponse>>> CalculateAsync(
        CalculateMonthlyTaxSummariesCommand command,
        CancellationToken cancellationToken)
    {
        if (!await owners.ExistsAsync(command.OwnerId, cancellationToken))
        {
            return Result<IReadOnlyList<MonthlyTaxSummaryResponse>>.Failure(
                "OwnerNotFound",
                "Owner profile was not found.");
        }

        var run = await accounting.GetLatestRunAsync(command.OwnerId, cancellationToken);
        if (run is null)
        {
            return Result<IReadOnlyList<MonthlyTaxSummaryResponse>>.Failure(
                "AccountingNotCalculated",
                "Calcule a contabilidade antes do resumo mensal fiscal.");
        }

        var gainLosses = await accounting.ListGainLossesByRunAsync(run.Id, cancellationToken);
        if (gainLosses.Count == 0)
        {
            return Result<IReadOnlyList<MonthlyTaxSummaryResponse>>.Success([]);
        }

        var transactionIds = gainLosses.Select(item => item.TransactionId).Distinct().ToList();
        var transactionList = await transactions.GetByIdsAsync(command.OwnerId, transactionIds, cancellationToken);
        var transactionById = transactionList.ToDictionary(transaction => transaction.Id);

        var batchIds = transactionList
            .Where(transaction => transaction.ImportBatchId is not null)
            .Select(transaction => transaction.ImportBatchId!.Value)
            .Distinct()
            .ToList();

        var batchById = await LoadImportBatchesAsync(command.OwnerId, batchIds, cancellationToken);
        var walletById = (await wallets.ListByOwnerAsync(command.OwnerId, cancellationToken))
            .ToDictionary(wallet => wallet.Id);

        var classificationPolicy = TaxCustodyClassificationPolicy.Default;
        var linesByPeriod = new Dictionary<(int Year, int Month), List<TaxableDisposalLine>>();

        foreach (var gainLoss in gainLosses)
        {
            if (!transactionById.TryGetValue(gainLoss.TransactionId, out var transaction))
            {
                continue;
            }

            ImportBatch? batch = null;
            if (transaction.ImportBatchId is Guid batchId)
            {
                batchById.TryGetValue(batchId, out batch);
            }

            Wallet? wallet = null;
            if (transaction.AccountId is Guid accountId)
            {
                walletById.TryGetValue(accountId, out wallet);
            }

            var classification = DisposalTaxCustodyClassifier.Classify(
                transaction,
                batch,
                wallet,
                classificationPolicy);
            var scope = classification.Scope;

            var in2291Channel = DisposalTaxCustodyClassifier.ClassifyIn2291Channel(
                scope,
                transaction,
                batch,
                wallet,
                classificationPolicy);

            var proceeds = gainLoss.ProceedsBrl ?? 0m;
            var isFee = proceeds == 0m && gainLoss.RealizedResultBrl < 0m;
            var period = BrazilReportingCalendar.GetYearMonth(gainLoss.EffectiveAt);

            var line = new TaxableDisposalLine(
                scope,
                in2291Channel,
                proceeds,
                gainLoss.RealizedResultBrl,
                isFee);

            var key = (period.Year, period.Month);
            if (!linesByPeriod.TryGetValue(key, out var bucket))
            {
                bucket = [];
                linesByPeriod[key] = bucket;
            }

            bucket.Add(line);
        }

        if (linesByPeriod.Count == 0)
        {
            return Result<IReadOnlyList<MonthlyTaxSummaryResponse>>.Success([]);
        }

        var calculatedAt = timeProvider.GetUtcNow();
        var exteriorAccumulatedByYear = new Dictionary<int, decimal>();
        var sortedPeriods = linesByPeriod.Keys.OrderBy(key => key.Year).ThenBy(key => key.Month).ToList();
        var responses = new List<MonthlyTaxSummaryResponse>();

        foreach (var (year, month) in sortedPeriods)
        {
            if (!exteriorAccumulatedByYear.TryGetValue(year, out var accumulatedBefore))
            {
                accumulatedBefore = 0m;
            }

            var figures = MonthlyTaxFiguresCalculator.Calculate(
                year,
                month,
                linesByPeriod[(year, month)],
                accumulatedBefore);

            exteriorAccumulatedByYear[year] = figures.AccumulatedProfitOrLossExteriorBrl;

            var shouldPersist = (command.Year is null || command.Year == year)
                                && (command.Month is null || command.Month == month);
            if (!shouldPersist)
            {
                continue;
            }

            var summary = await summaries.GetByPeriodAsync(command.OwnerId, year, month, cancellationToken);
            if (summary is null)
            {
                summary = MonthlyTaxSummary.Create(Guid.NewGuid(), command.OwnerId, year, month);
                await summaries.AddAsync(summary, cancellationToken);
            }

            summary.MarkAsCalculating();
            summary.SetNationalFigures(
                figures.TotalDisposalsNationalBrl,
                figures.TransactionCountNational,
                figures.TotalFeesNationalBrl,
                figures.ProfitOrLossNationalBrl,
                figures.TaxRateNationalPercent,
                figures.TaxDueNationalBrl);
            summary.SetExteriorFigures(
                figures.TotalDisposalsExteriorBrl,
                figures.TransactionCountExterior,
                figures.TotalFeesExteriorBrl,
                figures.ProfitOrLossExteriorBrl,
                figures.AccumulatedProfitOrLossExteriorBrl,
                figures.TaxDueExteriorBrl);
            summary.SetIn2291Bases(figures.BaseIn2291ExchangeBrl, figures.BaseIn2291BlockchainBrl);
            summary.MarkAsCalculated(calculatedAt);

            await summaries.UpdateAsync(summary, cancellationToken);
            responses.Add(MonthlyTaxSummaryMapper.ToResponse(summary));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<IReadOnlyList<MonthlyTaxSummaryResponse>>.Success(
            responses
                .OrderByDescending(item => item.Year)
                .ThenByDescending(item => item.Month)
                .ToList());
    }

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

public sealed class RecalculateMonthlyTaxSummaryHandler(CalculateMonthlyTaxSummariesHandler calculate)
{
    public async Task<Result<MonthlyTaxSummaryResponse>> HandleAsync(
        RecalculateMonthlyTaxSummaryCommand command,
        CancellationToken cancellationToken)
    {
        var result = await calculate.HandleAsync(
            new CalculateMonthlyTaxSummariesCommand(command.OwnerId, command.Year, command.Month),
            cancellationToken);

        if (!result.IsSuccess)
        {
            return Result<MonthlyTaxSummaryResponse>.Failure(result.Error!.Code, result.Error.Message);
        }

        var summary = result.Value!.FirstOrDefault();
        if (summary is null)
        {
            return Result<MonthlyTaxSummaryResponse>.Failure(
                "NoDisposalsInPeriod",
                "Não há alienações contabilizadas neste período.");
        }

        return Result<MonthlyTaxSummaryResponse>.Success(summary);
    }
}