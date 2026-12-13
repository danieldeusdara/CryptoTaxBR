using CryptoTaxBR.Domain.Tax;

namespace CryptoTaxBR.Application.Features.Reporting;

/// <summary>
/// Fontes de importação tratadas como custódia no exterior até haver escopo explícito na carteira.
/// </summary>
internal static class ForeignExchangeImportSources
{
    public static IReadOnlySet<string> DefaultKeys { get; } =
        ForeignExchangeImportSourceKeys.DefaultForeignExchangeKeys;
}