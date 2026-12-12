namespace CryptoTaxBR.Domain.Reconciliation;

public enum TransferMatchMethod
{
    Hash = 1,
    Address = 2,
    AmountTime = 3,
    Manual = 4,
}