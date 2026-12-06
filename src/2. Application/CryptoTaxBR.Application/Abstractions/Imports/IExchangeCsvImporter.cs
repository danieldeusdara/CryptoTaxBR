namespace CryptoTaxBR.Application.Abstractions.Imports;

public interface IExchangeCsvImporter
{
    string SourceKey { get; }

    string ParserVersion { get; }

    ExchangeCsvParseResult Parse(Stream stream, CancellationToken cancellationToken);
}

public static class ImportCsvLayouts
{
    public const string TradeHistory = "trade-history";
    public const string TransactionHistory = "transaction-history";
}

public sealed record ExchangeCsvParseResult(
    IReadOnlyList<ParsedCsvRow> Rows,
    IReadOnlyList<string> FileLevelErrors,
    string Layout = ImportCsvLayouts.TradeHistory);

public sealed record ParsedCsvRow(
    int RowNumber,
    string? SourceRecordId,
    string PayloadHash,
    string PayloadJson,
    string? RawLine,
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
    string? Account = null,
    string? Operation = null,
    string? Coin = null,
    decimal? Change = null,
    string? Remark = null,
    long? PreviewGroupKey = null);