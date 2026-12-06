namespace CryptoTaxBR.Domain.Transactions;

public enum TransactionType
{
    Trade = 1,
    Deposit = 2,
    Withdrawal = 3,
    Fee = 4,
    Transfer = 5,
    Unknown = 6,
}