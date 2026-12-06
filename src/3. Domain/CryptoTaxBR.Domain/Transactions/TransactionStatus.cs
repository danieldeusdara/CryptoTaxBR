namespace CryptoTaxBR.Domain.Transactions;

public enum TransactionStatus
{
    Imported = 1,
    Normalized = 2,
    NeedsReview = 3,
    Reviewed = 4,
    Reconciled = 5,
    Rejected = 6,
}