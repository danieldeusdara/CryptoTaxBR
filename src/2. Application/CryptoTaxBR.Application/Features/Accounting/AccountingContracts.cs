namespace CryptoTaxBR.Application.Features.Accounting;

public sealed record CalculateAccountingCommand(
    Guid OwnerId,
    DateTimeOffset? PeriodStart = null,
    DateTimeOffset? PeriodEnd = null);

public sealed record AssetGainLossSummaryResponse(
    Guid AssetId,
    string AssetSymbol,
    int DisposalCount,
    decimal TotalProceedsBrl,
    decimal TotalCostBrl,
    decimal NetRealizedResultBrl);

public sealed record CalculateAccountingResponse(
    Guid CalculationRunId,
    string PolicyVersion,
    DateTimeOffset CalculatedAt,
    int DisposalCount,
    int SkippedOwnTransferCount,
    int IncompleteDisposalCount,
    decimal TotalRealizedResultBrl,
    IReadOnlyList<AssetGainLossSummaryResponse> ByAsset,
    IReadOnlyList<string> Warnings);

public sealed record GetLatestAccountingSummaryQuery(Guid OwnerId);