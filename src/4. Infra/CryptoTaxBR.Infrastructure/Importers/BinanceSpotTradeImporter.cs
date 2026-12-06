using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CryptoTaxBR.Application.Abstractions.Imports;

namespace CryptoTaxBR.Infrastructure.Importers;

public sealed class BinanceSpotTradeImporter : IExchangeCsvImporter
{
    public const string BinanceSpotTradesSourceKey = CryptoTaxBR.Application.Features.Imports.ImportSourceKeys.BinanceSpotTrades;

    public string SourceKey => BinanceSpotTradesSourceKey;

    public string ParserVersion => "1.1.0";

    public ExchangeCsvParseResult Parse(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var fileLevelErrors = new List<string>();
        var rows = new List<ParsedCsvRow>();

        var headerLine = reader.ReadLine();
        if (headerLine is null)
        {
            fileLevelErrors.Add("Arquivo sem cabeçalho CSV.");
            return new ExchangeCsvParseResult(rows, fileLevelErrors);
        }

        var headers = BinanceCsvHeaderHelper.SplitCsvLine(headerLine);
        if (BinanceCsvHeaderHelper.IsTradeHistoryHeader(headers))
        {
            return ParseTradeHistory(reader, headers, fileLevelErrors, rows, cancellationToken);
        }

        if (BinanceCsvHeaderHelper.IsTransactionHistoryHeader(headers))
        {
            return ParseTransactionHistory(reader, headers, fileLevelErrors, rows, cancellationToken);
        }

        fileLevelErrors.Add(BuildUnrecognizedHeaderMessage(headers));
        return new ExchangeCsvParseResult(rows, fileLevelErrors);
    }

    private static ExchangeCsvParseResult ParseTradeHistory(
        StreamReader reader,
        IReadOnlyList<string> headers,
        List<string> fileLevelErrors,
        List<ParsedCsvRow> rows,
        CancellationToken cancellationToken)
    {
        var columnIndex = BinanceCsvHeaderHelper.BuildColumnIndex(headers);
        var rowNumber = 1;

        while (!reader.EndOfStream)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var line = reader.ReadLine();
            rowNumber++;

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            rows.Add(ParseTradeRow(rowNumber, line, columnIndex));
        }

        return new ExchangeCsvParseResult(rows, fileLevelErrors, ImportCsvLayouts.TradeHistory);
    }

    private static ExchangeCsvParseResult ParseTransactionHistory(
        StreamReader reader,
        IReadOnlyList<string> headers,
        List<string> fileLevelErrors,
        List<ParsedCsvRow> rows,
        CancellationToken cancellationToken)
    {
        var columnIndex = BinanceCsvHeaderHelper.BuildColumnIndex(headers);
        var rowNumber = 1;

        while (!reader.EndOfStream)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var line = reader.ReadLine();
            rowNumber++;

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            rows.Add(ParseTransactionRow(rowNumber, line, columnIndex));
        }

        AssignTransactionPreviewGroups(rows);

        return new ExchangeCsvParseResult(rows, fileLevelErrors, ImportCsvLayouts.TransactionHistory);
    }

    private static void AssignTransactionPreviewGroups(List<ParsedCsvRow> rows)
    {
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            var groupKey = row.OccurredAtUtc?.ToUnixTimeSeconds();
            if (groupKey is null)
            {
                continue;
            }

            rows[index] = row with { PreviewGroupKey = groupKey };
        }
    }

    private static ParsedCsvRow ParseTradeRow(int rowNumber, string line, IReadOnlyDictionary<string, int> columnIndex)
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        var columns = BinanceCsvHeaderHelper.SplitCsvLine(line);

        string GetColumn(params string[] aliases) =>
            BinanceCsvHeaderHelper.GetColumn(columns, columnIndex, aliases);

        var dateText = GetColumn("Date(UTC)", "UTC_Time", "Tempo", "Time", "Date");
        DateTimeOffset? occurredAtUtc = null;
        if (!TryParseUtcDate(dateText, out var parsedDate))
        {
            errors.Add("Data UTC inválida.");
        }
        else
        {
            occurredAtUtc = parsedDate;
        }

        var pair = GetColumn("Pair");
        if (string.IsNullOrWhiteSpace(pair))
        {
            errors.Add("Par (Pair) obrigatório.");
        }

        var side = GetColumn("Side");
        if (string.IsNullOrWhiteSpace(side))
        {
            errors.Add("Lado (Side) obrigatório.");
        }

        decimal? price = null;
        if (!BinanceQuantityParser.TryParseDecimal(GetColumn("Price"), out var parsedPrice))
        {
            errors.Add("Preço inválido.");
        }
        else if (parsedPrice < 0)
        {
            errors.Add("Preço não pode ser negativo.");
        }
        else
        {
            price = parsedPrice;
        }

        var executedText = GetColumn("Executed");
        decimal? executedQuantity = null;
        string? executedAsset = null;
        if (!BinanceQuantityParser.TryParse(executedText, out var parsedExecutedQty, out var parsedExecutedAsset))
        {
            errors.Add("Quantidade executada inválida.");
        }
        else if (parsedExecutedQty < 0)
        {
            errors.Add("Quantidade executada não pode ser negativa.");
        }
        else
        {
            executedQuantity = parsedExecutedQty;
            executedAsset = parsedExecutedAsset;
            if (executedAsset is null)
            {
                warnings.Add("Ativo executado não informado no campo Executed.");
            }
        }

        var amountText = GetColumn("Amount");
        decimal? quoteAmount = null;
        string? quoteAsset = null;
        if (!BinanceQuantityParser.TryParse(amountText, out var parsedQuoteAmount, out var parsedQuoteAsset))
        {
            errors.Add("Valor (Amount) inválido.");
        }
        else if (parsedQuoteAmount < 0)
        {
            errors.Add("Valor não pode ser negativo.");
        }
        else
        {
            quoteAmount = parsedQuoteAmount;
            quoteAsset = parsedQuoteAsset;
        }

        var feeText = GetColumn("Fee");
        decimal? feeQuantity = null;
        string? feeAsset = null;
        if (string.IsNullOrWhiteSpace(feeText))
        {
            warnings.Add("Taxa (Fee) ausente.");
        }
        else if (!BinanceQuantityParser.TryParse(feeText, out var parsedFeeQty, out var parsedFeeAsset))
        {
            errors.Add("Taxa (Fee) inválida.");
        }
        else if (parsedFeeQty < 0)
        {
            errors.Add("Taxa não pode ser negativa.");
        }
        else
        {
            feeQuantity = parsedFeeQty;
            feeAsset = parsedFeeAsset;
        }

        var payload = new
        {
            format = ImportCsvLayouts.TradeHistory,
            occurredAtUtc = occurredAtUtc?.ToString("O"),
            pair,
            side = side.ToUpperInvariant(),
            price,
            executedQuantity,
            executedAsset,
            quoteAmount,
            quoteAsset,
            feeQuantity,
            feeAsset,
            rawLine = line,
            warnings,
        };

        var payloadJson = JsonSerializer.Serialize(payload);
        var fingerprint = BuildTradeFingerprint(
            occurredAtUtc,
            pair,
            side,
            price,
            executedQuantity,
            executedAsset,
            quoteAmount,
            quoteAsset,
            feeQuantity,
            feeAsset);
        var payloadHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint)))
            .ToLowerInvariant();
        var sourceRecordId = $"binance-spot:{payloadHash}";

        return new ParsedCsvRow(
            rowNumber,
            sourceRecordId,
            payloadHash,
            payloadJson,
            line,
            occurredAtUtc,
            pair,
            side.ToUpperInvariant(),
            price,
            executedQuantity,
            executedAsset,
            quoteAmount,
            quoteAsset,
            feeQuantity,
            feeAsset,
            warnings,
            errors);
    }

    private static ParsedCsvRow ParseTransactionRow(int rowNumber, string line, IReadOnlyDictionary<string, int> columnIndex)
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        var columns = BinanceCsvHeaderHelper.SplitCsvLine(line);

        string GetColumn(params string[] aliases) =>
            BinanceCsvHeaderHelper.GetColumn(columns, columnIndex, aliases);

        var userId = GetColumn("ID do Usuário", "User_ID", "User ID");
        if (string.IsNullOrWhiteSpace(userId))
        {
            warnings.Add("ID do usuário ausente.");
        }

        var dateText = GetColumn("Tempo", "UTC_Time", "Time", "Date(UTC)", "Date");
        DateTimeOffset? occurredAtUtc = null;
        if (!TryParseUtcDate(dateText, out var parsedDate))
        {
            errors.Add("Tempo UTC inválido.");
        }
        else
        {
            occurredAtUtc = parsedDate;
        }

        var account = GetColumn("Conta", "Account");
        var operation = GetColumn("Operação", "Operation");
        if (string.IsNullOrWhiteSpace(operation))
        {
            errors.Add("Operação obrigatória.");
        }

        var coin = GetColumn("Moeda", "Coin");
        if (string.IsNullOrWhiteSpace(coin))
        {
            errors.Add("Moeda obrigatória.");
        }

        var changeText = GetColumn("Alterar", "Change");
        decimal? change = null;
        if (!TryParseSignedDecimal(changeText, out var parsedChange))
        {
            errors.Add("Valor em Alterar inválido.");
        }
        else
        {
            change = parsedChange;
        }

        var remark = GetColumn("Observação", "Remark");
        if (string.IsNullOrWhiteSpace(remark))
        {
            remark = null;
        }

        var payload = new
        {
            format = ImportCsvLayouts.TransactionHistory,
            userId,
            occurredAtUtc = occurredAtUtc?.ToString("O"),
            account,
            operation,
            coin = coin?.ToUpperInvariant(),
            change,
            remark,
            rawLine = line,
            warnings,
        };

        var payloadJson = JsonSerializer.Serialize(payload);
        var fingerprint = BuildTransactionFingerprint(
            userId,
            occurredAtUtc,
            account,
            operation,
            coin,
            change,
            remark,
            rowNumber);
        var payloadHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint)))
            .ToLowerInvariant();
        var sourceRecordId = $"binance-tx:{payloadHash}";

        return new ParsedCsvRow(
            rowNumber,
            sourceRecordId,
            payloadHash,
            payloadJson,
            line,
            occurredAtUtc,
            null,
            operation,
            null,
            change,
            coin?.ToUpperInvariant(),
            null,
            null,
            null,
            null,
            warnings,
            errors,
            account,
            operation,
            coin?.ToUpperInvariant(),
            change,
            remark);
    }

    private static string BuildUnrecognizedHeaderMessage(IReadOnlyList<string> headers)
    {
        var found = string.Join(", ", headers);
        return "Cabeçalho não reconhecido. Cabeçalho encontrado: "
            + found
            + ". Formatos aceitos: "
            + "Trade History — Date(UTC), Pair, Side, Price, Executed, Amount, Fee; "
            + "Transaction History — ID do Usuário/ User_ID, Tempo/UTC_Time, Conta/Account, Operação/Operation, Moeda/Coin, Alterar/Change, Observação/Remark.";
    }

    private static bool TryParseSignedDecimal(string? text, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text.Trim();
        if (decimal.TryParse(trimmed, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        return decimal.TryParse(trimmed, NumberStyles.Number, CultureInfo.GetCultureInfo("pt-BR"), out value);
    }

    private static string BuildTradeFingerprint(
        DateTimeOffset? occurredAtUtc,
        string pair,
        string side,
        decimal? price,
        decimal? executedQuantity,
        string? executedAsset,
        decimal? quoteAmount,
        string? quoteAsset,
        decimal? feeQuantity,
        string? feeAsset) =>
        string.Join(
            '|',
            occurredAtUtc?.ToUnixTimeMilliseconds() ?? 0,
            pair,
            side,
            price?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            executedQuantity?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            executedAsset ?? string.Empty,
            quoteAmount?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            quoteAsset ?? string.Empty,
            feeQuantity?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            feeAsset ?? string.Empty);

    private static string BuildTransactionFingerprint(
        string userId,
        DateTimeOffset? occurredAtUtc,
        string account,
        string operation,
        string? coin,
        decimal? change,
        string? remark,
        int rowNumber) =>
        string.Join(
            '|',
            userId,
            occurredAtUtc?.ToUnixTimeMilliseconds() ?? 0,
            account,
            operation,
            coin ?? string.Empty,
            change?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            remark ?? string.Empty,
            rowNumber);

    private static bool TryParseUtcDate(string text, out DateTimeOffset value)
    {
        var formats = new[]
        {
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd H:mm:ss",
            "dd/MM/yyyy HH:mm:ss",
            "MM/dd/yyyy HH:mm:ss",
        };

        foreach (var format in formats)
        {
            if (DateTimeOffset.TryParseExact(
                    text.Trim(),
                    format,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out value))
            {
                return true;
            }
        }

        return DateTimeOffset.TryParse(
            text.Trim(),
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out value);
    }
}