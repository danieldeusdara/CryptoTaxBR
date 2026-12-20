namespace CryptoTaxBR.Application.Features.Dashboard;

public sealed record GetDashboardQuery(Guid OwnerId);

public sealed record DashboardYearFiscalSummary(
    int Year,
    bool IsCurrentCalendarYear,
    decimal TotalDisposalsNationalBrl,
    decimal TotalDisposalsExteriorBrl,
    decimal EstimatedNetProfitOrLossBrl,
    decimal EstimatedTaxDueBrl);

public sealed record DashboardAssetPositionSummary(
    int Year,
    DateOnly ReferenceDate,
    int AssetCountWithBalance,
    decimal TotalAcquisitionValueBrl);

public sealed record DashboardAlerts(
    int IncompleteDisposalTransactionCount,
    int WalletsWithoutTaxCustodyScopeCount);

public sealed record GetDashboardResponse(
    DashboardYearFiscalSummary? FiscalSummary,
    DashboardAssetPositionSummary? AssetPosition,
    DashboardAlerts Alerts);