namespace CryptoTaxBR.Domain.Tax;

/// <summary>
/// Canal de custódia para bases IN RFB 2.291 (exchange vs blockchain).
/// </summary>
public enum In2291CustodyChannel
{
    Exchange = 1,
    Blockchain = 2,
}