using CryptoTaxBR.Application.Features.Imports;

namespace CryptoTaxBR.Application.Features.Reporting;

/// <summary>
/// Fontes de importação tratadas como custódia no exterior até haver vínculo explícito com carteira/conta.
/// </summary>
internal static class ForeignExchangeImportSources
{
    public static IReadOnlySet<string> DefaultKeys { get; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ImportSourceKeys.BinanceSpotTrades,
        };
}