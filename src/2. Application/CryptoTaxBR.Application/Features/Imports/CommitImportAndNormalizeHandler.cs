using System.Text.Json;
using CryptoTaxBR.Application.Abstractions.Imports;
using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Imports;

public sealed class CommitImportAndNormalizeHandler(
    IImportBatchRepository batches,
    IRawSourceRecordRepository rawRecords,
    ITransactionRepository transactions,
    IAssetRepository assets,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private readonly BinanceTransactionHistoryNormalizer _normalizer = new();
    private readonly ImportAssetResolver _assetResolver = new(assets, timeProvider);

    public Task<Result<CommitImportAndNormalizeResponse>> HandleAsync(
        CommitImportAndNormalizeCommand command,
        CancellationToken cancellationToken) =>
        Result<CommitImportAndNormalizeResponse>.CatchDomainAsync(() => HandleCoreAsync(command, cancellationToken));

    private async Task<Result<CommitImportAndNormalizeResponse>> HandleCoreAsync(
        CommitImportAndNormalizeCommand command,
        CancellationToken cancellationToken)
    {
        var batch = await batches.GetByIdForOwnerAsync(command.BatchId, command.OwnerId, cancellationToken);
        if (batch is null)
        {
            return Result<CommitImportAndNormalizeResponse>.Failure(
                "ImportBatchNotFound",
                "Lote de importação não encontrado.");
        }

        if (batch.Status is not ImportBatchStatus.Preview)
        {
            return Result<CommitImportAndNormalizeResponse>.Failure(
                "ImportBatchStatusInvalid",
                "Somente lotes em pré-visualização podem ser confirmados e normalizados.");
        }

        if (await transactions.ExistsByImportBatchAsync(batch.Id, cancellationToken))
        {
            return Result<CommitImportAndNormalizeResponse>.Failure(
                "ImportAlreadyNormalized",
                "Este lote já foi normalizado em transações.");
        }

        var records = await rawRecords.ListByBatchForUpdateAsync(batch.Id, cancellationToken);
        var imported = 0;
        var duplicates = 0;
        var errors = records.Count(record => record.ProcessingStatus == RawSourceProcessingStatus.Invalid);

        foreach (var record in records)
        {
            if (record.ProcessingStatus == RawSourceProcessingStatus.Invalid)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(record.SourceRecordId)
                && await rawRecords.ExistsCommittedSourceRecordAsync(
                    batch.OwnerId,
                    batch.SourceKey,
                    record.SourceRecordId,
                    cancellationToken))
            {
                record.MarkDuplicate("Registro já importado anteriormente para este titular.");
                duplicates++;
                continue;
            }

            record.MarkCommitted();
            imported++;
        }

        var lines = ParseTransactionHistoryLines(records);
        if (lines.Count == 0)
        {
            return Result<CommitImportAndNormalizeResponse>.Failure(
                "NormalizationSourceEmpty",
                "Nenhuma linha válida de Transaction History para normalizar.");
        }

        var now = timeProvider.GetUtcNow();
        var domainTransactions = new List<Transaction>();

        var groups = lines.GroupBy(line => (line.OccurredAtUtc.ToUnixTimeSeconds(), line.Account));
        foreach (var group in groups)
        {
            var groupLines = group.ToList();
            var draft = _normalizer.NormalizeGroup(
                batch.Id,
                groupLines[0].Account,
                groupLines[0].OccurredAtUtc,
                groupLines);

            var transaction = Transaction.CreateFromImport(
                Guid.NewGuid(),
                batch.OwnerId,
                batch.Id,
                draft.SourceRecordId,
                draft.ExternalId,
                draft.TransactionType,
                groupLines[0].OccurredAtUtc,
                now,
                draft.Status,
                draft.Description);

            foreach (var legDraft in draft.Legs)
            {
                var asset = await _assetResolver.ResolveCoinAsync(legDraft.CoinSymbol, cancellationToken);
                transaction.AddLeg(
                    Guid.NewGuid(),
                    asset.Id,
                    legDraft.Direction,
                    legDraft.Quantity,
                    valueBrl: null,
                    ValuationStatus.Unknown,
                    legDraft.Notes);
            }

            domainTransactions.Add(transaction);
        }

        batch.MarkCommitted(now, imported, duplicates, errors);
        await batches.UpdateAsync(batch, cancellationToken);
        await rawRecords.UpdateRangeAsync(records, cancellationToken);
        await transactions.AddRangeAsync(domainTransactions, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<CommitImportAndNormalizeResponse>.Success(
            new CommitImportAndNormalizeResponse(
                batch.Id,
                batch.Status,
                imported,
                duplicates,
                errors,
                domainTransactions.Count));
    }

    private static List<BinanceTransactionHistoryLine> ParseTransactionHistoryLines(IReadOnlyList<RawSourceRecord> records)
    {
        var lines = new List<BinanceTransactionHistoryLine>();

        foreach (var record in records)
        {
            if (record.ProcessingStatus is not RawSourceProcessingStatus.Committed)
            {
                continue;
            }

            if (!TryParseLine(record, out var line))
            {
                continue;
            }

            lines.Add(line);
        }

        return lines;
    }

    private static bool TryParseLine(RawSourceRecord record, out BinanceTransactionHistoryLine line)
    {
        line = null!;
        try
        {
            using var document = JsonDocument.Parse(record.PayloadJson);
            var root = document.RootElement;
            if (ReadString(root, "format") != ImportCsvLayouts.TransactionHistory)
            {
                return false;
            }

            var occurredAt = ReadDateTime(root, "occurredAtUtc");
            var coin = ReadString(root, "coin");
            var operation = ReadString(root, "operation");
            var change = ReadDecimal(root, "change");
            if (occurredAt is null || string.IsNullOrWhiteSpace(coin) || string.IsNullOrWhiteSpace(operation) || change is null)
            {
                return false;
            }

            line = new BinanceTransactionHistoryLine(
                record.Id,
                record.SourceRecordId,
                occurredAt.Value,
                ReadString(root, "account") ?? string.Empty,
                operation,
                coin,
                change.Value,
                ReadString(root, "remark"));

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string? ReadString(JsonElement root, string property) =>
        root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static decimal? ReadDecimal(JsonElement root, string property)
    {
        if (!root.TryGetProperty(property, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number => value.GetDecimal(),
            JsonValueKind.String when decimal.TryParse(
                value.GetString(),
                System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture,
                out var parsed) => parsed,
            _ => null,
        };
    }

    private static DateTimeOffset? ReadDateTime(JsonElement root, string property)
    {
        if (!root.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return DateTimeOffset.TryParse(
            value.GetString(),
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal,
            out var parsed)
            ? parsed
            : null;
    }
}