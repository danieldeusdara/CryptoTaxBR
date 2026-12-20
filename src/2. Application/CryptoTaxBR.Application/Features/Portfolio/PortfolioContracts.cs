namespace CryptoTaxBR.Application.Features.Portfolio;

public sealed record GetCurrentPortfolioQuery(Guid OwnerId);

public sealed record GetCurrentPortfolioResponse(
    DateTimeOffset AsOf,
    IReadOnlyList<PortfolioPositionLineResponse> Positions,
    decimal TotalCostBasisBrl,
    decimal? TotalMarketValueBrl,
    decimal? TotalUnrealizedProfitOrLossBrl,
    IReadOnlyList<string> Warnings);

public sealed record PortfolioPositionLineResponse(
    Guid AssetId,
    string AssetSymbol,
    string AssetName,
    decimal Quantity,
    decimal AverageUnitCostBrl,
    decimal CostBasisBrl,
    bool CostBasisKnown,
    decimal? MarketPriceBrl,
    bool MarketPriceAvailable,
    decimal? MarketValueBrl,
    decimal? UnrealizedProfitOrLossBrl,
    decimal? UnrealizedProfitOrLossPercent);