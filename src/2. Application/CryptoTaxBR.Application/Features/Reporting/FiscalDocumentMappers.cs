using System.Globalization;
using CryptoTaxBR.Domain.Reporting.FiscalDocuments;

namespace CryptoTaxBR.Application.Features.Reporting;

internal static class FiscalDocumentMappers
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static GcapDocumentResponse ToResponse(GcapDocument document) =>
        new(
            document.DocumentId,
            document.MonthlyTaxSummaryId,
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
            BuildGcapPreview(document),
            FiscalDocumentExport.ToJsonFile(document));

    public static DarfDocumentResponse ToResponse(DarfDocument document) =>
        new(
            document.DocumentId,
            document.MonthlyTaxSummaryId,
            document.CompetenceYear,
            document.CompetenceMonth,
            document.RevenueCode,
            document.RevenueDescription,
            document.PrincipalAmountBrl,
            document.DueDate,
            document.GeneratedAt,
            BuildDarfPreview(document),
            FiscalDocumentExport.ToJsonFile(document));

    public static DeCriptoReportResponse ToResponse(DeCriptoReport report) =>
        new(
            report.DocumentId,
            report.MonthlyTaxSummaryId,
            report.Year,
            report.Month,
            report.BaseExchangeBrl,
            report.BaseBlockchainBrl,
            report.TotalDisposalsExteriorBrl,
            report.TransactionCountExterior,
            report.ProfitOrLossExteriorBrl,
            report.GeneratedAt,
            BuildDeCriptoPreview(report),
            FiscalDocumentExport.ToJsonFile(report));

    private static IReadOnlyList<FiscalDocumentPreviewLine> BuildGcapPreview(GcapDocument document) =>
    [
        new("Documento", "GCAP — ganho de capital (pré-visualização estruturada)"),
        new("Competência", FormatPeriod(document.Year, document.Month)),
        new("Total de alienações (R$)", FormatMoney(document.TotalDisposalsBrl)),
        new("Nº de transações", document.TransactionCount.ToString(PtBr)),
        new("Taxas (R$)", FormatMoney(document.TotalFeesBrl)),
        new("Lucro/prejuízo (R$)", FormatMoney(document.ProfitOrLossBrl)),
        new("Ganho tributável (R$)", FormatMoney(document.TaxableGainBrl)),
        new("Alíquota (%)", FormatRate(document.TaxRatePercent)),
        new("IR devido (R$)", FormatMoney(document.TaxDueBrl)),
        new("Gerado em", FormatDateTime(document.GeneratedAt)),
        new("Aviso", "Não é o arquivo oficial da Receita Federal."),
    ];

    private static IReadOnlyList<FiscalDocumentPreviewLine> BuildDarfPreview(DarfDocument document) =>
    [
        new("Documento", "DARF — pré-visualização estruturada"),
        new("Competência", FormatPeriod(document.CompetenceYear, document.CompetenceMonth)),
        new("Código da receita", document.RevenueCode),
        new("Descrição", document.RevenueDescription),
        new("Valor principal (R$)", FormatMoney(document.PrincipalAmountBrl)),
        new("Vencimento", document.DueDate.ToString("dd/MM/yyyy", PtBr)),
        new("Gerado em", FormatDateTime(document.GeneratedAt)),
        new("Aviso", "Não é o DARF oficial; confira códigos e vencimento antes do pagamento."),
    ];

    private static IReadOnlyList<FiscalDocumentPreviewLine> BuildDeCriptoPreview(DeCriptoReport report) =>
    [
        new("Documento", "DeCripto / IN 2291 — pré-visualização estruturada"),
        new("Competência", FormatPeriod(report.Year, report.Month)),
        new("Base Exchange (R$)", FormatMoney(report.BaseExchangeBrl)),
        new("Base Blockchain (R$)", FormatMoney(report.BaseBlockchainBrl)),
        new("Total alienações exterior (R$)", FormatMoney(report.TotalDisposalsExteriorBrl)),
        new("Nº transações exterior", report.TransactionCountExterior.ToString(PtBr)),
        new("Lucro/prejuízo exterior (R$)", FormatMoney(report.ProfitOrLossExteriorBrl)),
        new("Gerado em", FormatDateTime(report.GeneratedAt)),
        new("Aviso", "Não é o arquivo oficial DeCripto da Receita Federal."),
    ];

    private static string FormatPeriod(int year, int month) =>
        $"{month:00}/{year}";

    private static string FormatMoney(decimal value) =>
        value.ToString("N2", PtBr);

    private static string FormatRate(decimal value) =>
        value.ToString("N2", PtBr) + "%";

    private static string FormatDateTime(DateTimeOffset value) =>
        value.ToLocalTime().ToString("dd/MM/yyyy HH:mm", PtBr);
}