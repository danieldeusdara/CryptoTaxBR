using CryptoTaxBR.Application.Abstractions.Imports;
using CryptoTaxBR.Domain.Imports;

namespace CryptoTaxBR.Application.Features.Imports;

public static class ImportSourceKeys
{
    public const string BinanceSpotTrades =
        CryptoTaxBR.Domain.Tax.ForeignExchangeImportSourceKeys.BinanceSpotTrades;
}

public sealed record ImportPreviewLineResponse(
    int RowNumber,
    string? SourceRecordId,
    DateTimeOffset? OccurredAtUtc,
    string? Pair,
    string? Side,
    decimal? Price,
    decimal? ExecutedQuantity,
    string? ExecutedAsset,
    decimal? QuoteAmount,
    string? QuoteAsset,
    decimal? FeeQuantity,
    string? FeeAsset,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<string> Errors,
    bool IsValid,
    string? Account = null,
    string? Operation = null,
    string? Coin = null,
    decimal? Change = null,
    string? Remark = null,
    long? PreviewGroupKey = null);

public sealed record ImportPreviewResponse(
    Guid BatchId,
    Guid OwnerId,
    string SourceKey,
    string ParserVersion,
    ImportBatchStatus Status,
    string? OriginalFileName,
    string? FileHash,
    int RowCount,
    int ErrorCount,
    int WarningCount,
    IReadOnlyList<ImportPreviewLineResponse> Lines,
    string Layout = ImportCsvLayouts.TradeHistory);

public sealed record UploadCsvCommand(
    Guid OwnerId,
    string SourceKey,
    string FileName,
    byte[] FileContent);

public sealed record GetImportPreviewQuery(Guid BatchId, Guid OwnerId);

public sealed record CommitImportCommand(Guid BatchId, Guid OwnerId);

public sealed record CommitImportResponse(
    Guid BatchId,
    ImportBatchStatus Status,
    int ImportedCount,
    int DuplicateCount,
    int ErrorCount);

public sealed record CommitImportAndNormalizeCommand(Guid BatchId, Guid OwnerId);

public sealed record CommitImportAndNormalizeResponse(
    Guid BatchId,
    ImportBatchStatus Status,
    int ImportedRawCount,
    int DuplicateCount,
    int RawErrorCount,
    int TransactionsCreated);