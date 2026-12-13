using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Reporting.FiscalDocuments;

namespace CryptoTaxBR.Application.Features.Reporting;

public sealed class GenerateGcapHandler(
    IMonthlyTaxSummaryRepository summaries,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public Task<Result<GcapDocumentResponse>> HandleAsync(
        GenerateFiscalDocumentCommand command,
        CancellationToken cancellationToken) =>
        Result<GcapDocumentResponse>.CatchDomainAsync(
            () => HandleCoreAsync(command, cancellationToken));

    private async Task<Result<GcapDocumentResponse>> HandleCoreAsync(
        GenerateFiscalDocumentCommand command,
        CancellationToken cancellationToken)
    {
        var summary = await summaries.GetByPeriodAsync(
            command.OwnerId,
            command.Year,
            command.Month,
            cancellationToken);

        if (summary is null || summary.OwnerId != command.OwnerId)
        {
            return Result<GcapDocumentResponse>.Failure(
                "SummaryNotFound",
                "Resumo mensal não encontrado para o período informado.");
        }

        var documentId = Guid.NewGuid();
        var generatedAt = timeProvider.GetUtcNow();
        var document = GcapDocument.CreateFromSummary(summary, documentId, generatedAt);

        summary.AttachDocuments(document.DocumentId.ToString("N"), summary.DarfDocumentId);
        await summaries.UpdateAsync(summary, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<GcapDocumentResponse>.Success(FiscalDocumentMappers.ToResponse(document));
    }
}

public sealed class GenerateDarfHandler(
    IMonthlyTaxSummaryRepository summaries,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public Task<Result<DarfDocumentResponse>> HandleAsync(
        GenerateFiscalDocumentCommand command,
        CancellationToken cancellationToken) =>
        Result<DarfDocumentResponse>.CatchDomainAsync(
            () => HandleCoreAsync(command, cancellationToken));

    private async Task<Result<DarfDocumentResponse>> HandleCoreAsync(
        GenerateFiscalDocumentCommand command,
        CancellationToken cancellationToken)
    {
        var summary = await summaries.GetByPeriodAsync(
            command.OwnerId,
            command.Year,
            command.Month,
            cancellationToken);

        if (summary is null || summary.OwnerId != command.OwnerId)
        {
            return Result<DarfDocumentResponse>.Failure(
                "SummaryNotFound",
                "Resumo mensal não encontrado para o período informado.");
        }

        var documentId = Guid.NewGuid();
        var generatedAt = timeProvider.GetUtcNow();
        var document = DarfDocument.CreateFromSummary(summary, documentId, generatedAt);

        summary.AttachDocuments(summary.GcapDocumentId, document.DocumentId.ToString("N"));
        await summaries.UpdateAsync(summary, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<DarfDocumentResponse>.Success(FiscalDocumentMappers.ToResponse(document));
    }
}

public sealed class GenerateDeCriptoHandler(
    IMonthlyTaxSummaryRepository summaries,
    TimeProvider timeProvider)
{
    public Task<Result<DeCriptoReportResponse>> HandleAsync(
        GenerateFiscalDocumentCommand command,
        CancellationToken cancellationToken) =>
        Result<DeCriptoReportResponse>.CatchDomainAsync(
            () => HandleCoreAsync(command, cancellationToken));

    private async Task<Result<DeCriptoReportResponse>> HandleCoreAsync(
        GenerateFiscalDocumentCommand command,
        CancellationToken cancellationToken)
    {
        var summary = await summaries.GetByPeriodAsync(
            command.OwnerId,
            command.Year,
            command.Month,
            cancellationToken);

        if (summary is null || summary.OwnerId != command.OwnerId)
        {
            return Result<DeCriptoReportResponse>.Failure(
                "SummaryNotFound",
                "Resumo mensal não encontrado para o período informado.");
        }

        var documentId = Guid.NewGuid();
        var generatedAt = timeProvider.GetUtcNow();
        var report = DeCriptoReport.CreateFromSummary(summary, documentId, generatedAt);

        return Result<DeCriptoReportResponse>.Success(FiscalDocumentMappers.ToResponse(report));
    }
}