using System.Globalization;
using System.Text;

namespace CryptoTaxBR.Infrastructure.Importers;

internal static class BinanceCsvHeaderHelper
{
    public static string Normalize(string header) =>
        RemoveDiacritics(header.Trim().ToUpperInvariant());

    public static bool IsTradeHistoryHeader(IReadOnlyList<string> headers)
    {
        var normalized = headers.Select(Normalize).ToHashSet(StringComparer.Ordinal);
        return normalized.Contains(Normalize("Pair"))
            && normalized.Contains(Normalize("Side"))
            && normalized.Contains(Normalize("Price"))
            && (normalized.Contains(Normalize("Date(UTC)"))
                || normalized.Contains(Normalize("Date"))
                || normalized.Contains(Normalize("UTC_Time")));
    }

    public static bool IsTransactionHistoryHeader(IReadOnlyList<string> headers)
    {
        var normalized = headers.Select(Normalize).ToHashSet(StringComparer.Ordinal);
        var hasOperation = normalized.Contains(Normalize("Operação"))
            || normalized.Contains(Normalize("Operation"));
        var hasChange = normalized.Contains(Normalize("Alterar"))
            || normalized.Contains(Normalize("Change"));
        var hasCoin = normalized.Contains(Normalize("Moeda"))
            || normalized.Contains(Normalize("Coin"));
        var hasTime = normalized.Contains(Normalize("Tempo"))
            || normalized.Contains(Normalize("UTC_Time"))
            || normalized.Contains(Normalize("Time"))
            || normalized.Contains(Normalize("Date(UTC)"));

        return hasOperation && hasChange && hasCoin && hasTime;
    }

    public static Dictionary<string, int> BuildColumnIndex(IReadOnlyList<string> headers)
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var index = 0; index < headers.Count; index++)
        {
            map[Normalize(headers[index])] = index;
        }

        return map;
    }

    public static string GetColumn(string[] columns, IReadOnlyDictionary<string, int> columnIndex, params string[] headerAliases)
    {
        foreach (var alias in headerAliases)
        {
            if (columnIndex.TryGetValue(Normalize(alias), out var index) && index < columns.Length)
            {
                return columns[index].Trim();
            }
        }

        return string.Empty;
    }

    public static string[] SplitCsvLine(string line)
    {
        var values = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (character == '"')
            {
                inQuotes = !inQuotes;
                continue;
            }

            if (character == ',' && !inQuotes)
            {
                values.Add(current.ToString());
                current.Clear();
                continue;
            }

            current.Append(character);
        }

        values.Add(current.ToString());
        return values.ToArray();
    }

    private static string RemoveDiacritics(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}