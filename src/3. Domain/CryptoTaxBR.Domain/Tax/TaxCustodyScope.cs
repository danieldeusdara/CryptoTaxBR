namespace CryptoTaxBR.Domain.Tax;

/// <summary>
/// Escopo de custódia configurado na carteira ou inferido para apuração (Nacional vs Exterior).
/// <see cref="Blockchain"/> é autocustódia tratada como Nacional na isenção mensal de R$ 35 mil.
/// </summary>
public enum TaxCustodyScope
{
    Unspecified = 0,
    National = 1,
    Exterior = 2,
    Blockchain = 3,
}