using System.Text.Json;
using System.Text.Json.Serialization;
using CryptoTaxBR.Domain.Reporting.FiscalDocuments;

namespace CryptoTaxBR.Application.Features.Reporting;

public sealed record FiscalDocumentFileExport(
    string FileName,
    string ContentType,
    string Content);

public static class FiscalDocumentExport
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static FiscalDocumentFileExport ToJsonFile(GcapDocument document) =>
        new(
            BuildFileName("GCAP", document.Year, document.Month),
            "application/json",
            Serialize(new GcapDocumentJsonExport(
                DocumentKind: "GCAP",
                document.DocumentId,
                document.MonthlyTaxSummaryId,
                document.OwnerId,
                document.Year,
                document.Month,
                document.TotalDisposalsBrl,
                document.TransactionCount,
                document.TotalFeesBrl,
                document.ProfitOrLossBrl,
                document.TaxableGainBrl,
                document.TaxRatePercent,
                document.TaxDueBrl,
                document.GeneratedAt,
                OfficialLayoutDisclaimer)));

    public static FiscalDocumentFileExport ToJsonFile(DarfDocument document) =>
        new(
            BuildFileName("DARF", document.CompetenceYear, document.CompetenceMonth),
            "application/json",
            Serialize(new DarfDocumentJsonExport(
                DocumentKind: "DARF",
                document.DocumentId,
                document.MonthlyTaxSummaryId,
                document.OwnerId,
                document.CompetenceYear,
                document.CompetenceMonth,
                document.RevenueCode,
                document.RevenueDescription,
                document.PrincipalAmountBrl,
                document.DueDate,
                document.GeneratedAt,
                OfficialLayoutDisclaimer)));

    public static FiscalDocumentFileExport ToJsonFile(DeCriptoReport document) =>
        new(
            BuildFileName("DeCripto", document.Year, document.Month),
            "application/json",
            Serialize(new DeCriptoReportJsonExport(
                DocumentKind: "DeCripto",
                document.DocumentId,
                document.MonthlyTaxSummaryId,
                document.OwnerId,
                document.Year,
                document.Month,
                document.BaseExchangeBrl,
                document.BaseBlockchainBrl,
                document.TotalDisposalsExteriorBrl,
                document.TransactionCountExterior,
                document.ProfitOrLossExteriorBrl,
                document.GeneratedAt,
                OfficialLayoutDisclaimer)));

    public static string BuildFileName(string documentKind, int year, int month) =>
        $"{documentKind}-{year}-{month:00}.json";

    private const string OfficialLayoutDisclaimer =
        "Conteúdo estruturado para apoio à preparação fiscal. Não é layout oficial da Receita Federal.";

    private static string Serialize<T>(T payload) =>
        JsonSerializer.Serialize(payload, JsonOptions);
}

internal sealed record GcapDocumentJsonExport(
    string DocumentKind,
    Guid DocumentId,
    Guid MonthlyTaxSummaryId,
    Guid OwnerId,
    int Year,
    int Month,
    decimal TotalDisposalsBrl,
    int TransactionCount,
    decimal TotalFeesBrl,
    decimal ProfitOrLossBrl,
    decimal TaxableGainBrl,
    decimal TaxRatePercent,
    decimal TaxDueBrl,
    DateTimeOffset GeneratedAt,
    string Disclaimer);

internal sealed record DarfDocumentJsonExport(
    string DocumentKind,
    Guid DocumentId,
    Guid MonthlyTaxSummaryId,
    Guid OwnerId,
    int CompetenceYear,
    int CompetenceMonth,
    string RevenueCode,
    string RevenueDescription,
    decimal PrincipalAmountBrl,
    DateOnly DueDate,
    DateTimeOffset GeneratedAt,
    string Disclaimer);

internal sealed record DeCriptoReportJsonExport(
    string DocumentKind,
    Guid DocumentId,
    Guid MonthlyTaxSummaryId,
    Guid OwnerId,
    int Year,
    int Month,
    decimal BaseExchangeBrl,
    decimal BaseBlockchainBrl,
    decimal TotalDisposalsExteriorBrl,
    int TransactionCountExterior,
    decimal ProfitOrLossExteriorBrl,
    DateTimeOffset GeneratedAt,
    string Disclaimer);