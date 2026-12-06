using System.Security.Cryptography;
using System.Text.Json;
using CryptoTaxBR.Application.Abstractions.Imports;
using static CryptoTaxBR.Application.Abstractions.Imports.ImportCsvLayouts;
using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Imports;

namespace CryptoTaxBR.Application.Features.Imports;

internal static class ImportPreviewMapper
{
    public static ImportPreviewLineResponse ToLine(ParsedCsvRow row) =>
        new(
            row.RowNumber,
            row.SourceRecordId,
            row.OccurredAtUtc,
            row.Pair,
            row.Side,
            row.Price,
            row.ExecutedQuantity,
            row.ExecutedAsset,
            row.QuoteAmount,
            row.QuoteAsset,
            row.FeeQuantity,
            row.FeeAsset,
            row.Warnings,
            row.Errors,
            row.Errors.Count == 0,
            row.Account,
            row.Operation,
            row.Coin,
            row.Change,
            row.Remark,
            row.PreviewGroupKey);

    public static ImportPreviewResponse ToPreview(
        ImportBatch batch,
        IReadOnlyList<ImportPreviewLineResponse> lines,
        string layout = TradeHistory) =>
        new(
            batch.Id,
            batch.OwnerId,
            batch.SourceKey,
            batch.ParserVersion,
            batch.Status,
            batch.OriginalFileName,
            batch.FileHash,
            batch.RowCount,
            batch.ErrorCount,
            batch.WarningCount,
            lines,
            layout);

    public static IReadOnlyList<ImportPreviewLineResponse> OrderPreviewLines(
        IReadOnlyList<ImportPreviewLineResponse> lines,
        string layout)
    {
        if (layout != TransactionHistory)
        {
            return lines;
        }

        return lines
            .OrderBy(line => line.PreviewGroupKey ?? long.MaxValue)
            .ThenBy(line => line.RowNumber)
            .ToList();
    }
}

public sealed class UploadCsvHandler(
    IExchangeCsvImporterResolver importerResolver,
    IOwnerProfileRepository owners,
    IImportBatchRepository batches,
    IRawSourceRecordRepository rawRecords,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public Task<Result<ImportPreviewResponse>> HandleAsync(
        UploadCsvCommand command,
        CancellationToken cancellationToken) =>
        Result<ImportPreviewResponse>.CatchDomainAsync(() => HandleCoreAsync(command, cancellationToken));

    private async Task<Result<ImportPreviewResponse>> HandleCoreAsync(
        UploadCsvCommand command,
        CancellationToken cancellationToken)
    {
        if (!await owners.ExistsAsync(command.OwnerId, cancellationToken))
        {
            return Result<ImportPreviewResponse>.Failure("OwnerNotFound", "Owner profile was not found.");
        }

        if (command.FileContent.Length == 0)
        {
            return Result<ImportPreviewResponse>.Failure("FileEmpty", "O arquivo CSV está vazio.");
        }

        IExchangeCsvImporter importer;
        try
        {
            importer = importerResolver.Resolve(command.SourceKey);
        }
        catch (KeyNotFoundException)
        {
            return Result<ImportPreviewResponse>.Failure(
                "ImporterNotFound",
                "Exchange ou formato de importação não suportado.");
        }

        var now = timeProvider.GetUtcNow();
        var fileHash = Convert.ToHexString(SHA256.HashData(command.FileContent)).ToLowerInvariant();
        var batch = ImportBatch.Create(
            Guid.NewGuid(),
            command.OwnerId,
            ImportSourceType.ExchangeCsv,
            importer.SourceKey,
            importer.ParserVersion,
            accountId: null,
            command.FileName,
            fileHash,
            now);

        batch.MarkParsing(now);
        await batches.AddAsync(batch, cancellationToken);

        ExchangeCsvParseResult parseResult;
        await using (var stream = new MemoryStream(command.FileContent, writable: false))
        {
            parseResult = importer.Parse(stream, cancellationToken);
        }

        if (parseResult.FileLevelErrors.Count > 0)
        {
            batch.MarkFailed();
            await batches.UpdateAsync(batch, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<ImportPreviewResponse>.Failure(
                "CsvParseFailed",
                string.Join(' ', parseResult.FileLevelErrors));
        }

        var domainRecords = new List<RawSourceRecord>();
        var previewLines = new List<ImportPreviewLineResponse>();
        var errorCount = 0;
        var warningCount = 0;

        foreach (var row in parseResult.Rows)
        {
            errorCount += row.Errors.Count > 0 ? 1 : 0;
            warningCount += row.Warnings.Count;

            var status = row.Errors.Count == 0
                ? RawSourceProcessingStatus.Valid
                : RawSourceProcessingStatus.Invalid;

            domainRecords.Add(RawSourceRecord.Create(
                Guid.NewGuid(),
                batch.Id,
                row.SourceRecordId,
                row.RowNumber,
                row.PayloadJson,
                row.PayloadHash,
                now,
                status,
                row.Errors.Count > 0 ? "RowValidationFailed" : null,
                row.Errors.Count > 0 ? string.Join("; ", row.Errors) : null));

            previewLines.Add(ImportPreviewMapper.ToLine(row));
        }

        var summaryJson = JsonSerializer.Serialize(new
        {
            batch.FileHash,
            parseResult.Rows.Count,
            errorCount,
            warningCount,
        });

        batch.MarkPreview(parseResult.Rows.Count, errorCount, warningCount, summaryJson);
        await batches.UpdateAsync(batch, cancellationToken);
        await rawRecords.AddRangeAsync(domainRecords, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var ordered = ImportPreviewMapper.OrderPreviewLines(previewLines, parseResult.Layout);
        return Result<ImportPreviewResponse>.Success(
            ImportPreviewMapper.ToPreview(batch, ordered, parseResult.Layout));
    }
}

public sealed class GetImportPreviewHandler(
    IImportBatchRepository batches,
    IRawSourceRecordRepository rawRecords)
{
    public async Task<Result<ImportPreviewResponse>> HandleAsync(
        GetImportPreviewQuery query,
        CancellationToken cancellationToken)
    {
        var batch = await batches.GetByIdForOwnerAsync(query.BatchId, query.OwnerId, cancellationToken);
        if (batch is null)
        {
            return Result<ImportPreviewResponse>.Failure("ImportBatchNotFound", "Lote de importação não encontrado.");
        }

        var records = await rawRecords.ListByBatchAsync(batch.Id, cancellationToken);
        var lines = records
            .OrderBy(record => record.RowNumber)
            .Select(MapRecordToPreviewLine)
            .ToList();

        var layout = DetectLayout(records);
        var ordered = ImportPreviewMapper.OrderPreviewLines(lines, layout);
        return Result<ImportPreviewResponse>.Success(ImportPreviewMapper.ToPreview(batch, ordered, layout));
    }

    private static string DetectLayout(IReadOnlyList<RawSourceRecord> records)
    {
        if (records.Count == 0)
        {
            return TradeHistory;
        }

        using var document = JsonDocument.Parse(records[0].PayloadJson);
        return ReadString(document.RootElement, "format") ?? TradeHistory;
    }

    private static ImportPreviewLineResponse MapRecordToPreviewLine(RawSourceRecord record)
    {
        using var document = JsonDocument.Parse(record.PayloadJson);
        var root = document.RootElement;
        var isTransaction = ReadString(root, "format") == TransactionHistory;

        var occurredAtUtc = ReadDateTime(root, "occurredAtUtc");
        var previewGroupKey = occurredAtUtc?.ToUnixTimeSeconds();

        return new ImportPreviewLineResponse(
            record.RowNumber ?? 0,
            record.SourceRecordId,
            occurredAtUtc,
            ReadString(root, "pair"),
            isTransaction ? ReadString(root, "operation") : ReadString(root, "side"),
            ReadDecimal(root, "price"),
            isTransaction ? ReadDecimal(root, "change") : ReadDecimal(root, "executedQuantity"),
            isTransaction ? ReadString(root, "coin") : ReadString(root, "executedAsset"),
            ReadDecimal(root, "quoteAmount"),
            ReadString(root, "quoteAsset"),
            ReadDecimal(root, "feeQuantity"),
            ReadString(root, "feeAsset"),
            ReadStringList(root, "warnings"),
            string.IsNullOrWhiteSpace(record.ErrorMessage)
                ? []
                : record.ErrorMessage.Split("; ", StringSplitOptions.RemoveEmptyEntries),
            record.ProcessingStatus is RawSourceProcessingStatus.Valid
                or RawSourceProcessingStatus.Pending
                or RawSourceProcessingStatus.Committed,
            isTransaction ? ReadString(root, "account") : null,
            isTransaction ? ReadString(root, "operation") : null,
            isTransaction ? ReadString(root, "coin") : null,
            isTransaction ? ReadDecimal(root, "change") : null,
            isTransaction ? ReadString(root, "remark") : null,
            isTransaction ? previewGroupKey : null);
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

    private static IReadOnlyList<string> ReadStringList(JsonElement root, string property)
    {
        if (!root.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return value.EnumerateArray()
            .Where(item => item.ValueKind == JsonValueKind.String)
            .Select(item => item.GetString() ?? string.Empty)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .ToList();
    }
}

public sealed class CommitImportHandler(
    IImportBatchRepository batches,
    IRawSourceRecordRepository rawRecords,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public Task<Result<CommitImportResponse>> HandleAsync(
        CommitImportCommand command,
        CancellationToken cancellationToken) =>
        Result<CommitImportResponse>.CatchDomainAsync(() => HandleCoreAsync(command, cancellationToken));

    private async Task<Result<CommitImportResponse>> HandleCoreAsync(
        CommitImportCommand command,
        CancellationToken cancellationToken)
    {
        var batch = await batches.GetByIdForOwnerAsync(command.BatchId, command.OwnerId, cancellationToken);
        if (batch is null)
        {
            return Result<CommitImportResponse>.Failure("ImportBatchNotFound", "Lote de importação não encontrado.");
        }

        if (batch.Status is not ImportBatchStatus.Preview)
        {
            return Result<CommitImportResponse>.Failure(
                "ImportBatchStatusInvalid",
                "Somente lotes em pré-visualização podem ser confirmados.");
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

        batch.MarkCommitted(timeProvider.GetUtcNow(), imported, duplicates, errors);
        await batches.UpdateAsync(batch, cancellationToken);
        await rawRecords.UpdateRangeAsync(records, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<CommitImportResponse>.Success(
            new CommitImportResponse(batch.Id, batch.Status, imported, duplicates, errors));
    }
}