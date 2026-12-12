namespace CryptoTaxBR.Domain.Reconciliation;

public enum TransferMatchStatus
{
    Suggested = 1,
    Accepted = 2,
    Rejected = 3,
    Unmatched = 4,
    NeedsReview = 5,
}