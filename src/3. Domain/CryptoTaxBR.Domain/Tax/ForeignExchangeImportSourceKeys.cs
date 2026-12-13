namespace CryptoTaxBR.Domain.Tax;

/// <summary>
/// Chaves de importação tratadas como custódia no exterior quando a carteira não define escopo.
/// </summary>
public static class ForeignExchangeImportSourceKeys
{
    public const string BinanceSpotTrades = "binance-spot-trades";

    public static IReadOnlySet<string> DefaultForeignExchangeKeys { get; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            BinanceSpotTrades,
        };
}