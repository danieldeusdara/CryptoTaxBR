using CryptoTaxBR.Domain.Tax;

namespace CryptoTaxBR.Application.Features.Tax;

public static class TaxCustodyScopeLabels
{
    public static string ToPortuguese(TaxCustodyScope scope) => scope switch
    {
        TaxCustodyScope.National => "Nacional",
        TaxCustodyScope.Exterior => "Exterior",
        TaxCustodyScope.Blockchain => "Blockchain (Nacional)",
        TaxCustodyScope.Unspecified => "Inferir",
        _ => scope.ToString(),
    };

    public static string SourceToPortuguese(TaxCustodyClassificationSource source) => source switch
    {
        TaxCustodyClassificationSource.WalletScope => "Carteira",
        TaxCustodyClassificationSource.ImportSource => "Importação",
        TaxCustodyClassificationSource.FallbackNational => "Padrão",
        _ => source.ToString(),
    };
}