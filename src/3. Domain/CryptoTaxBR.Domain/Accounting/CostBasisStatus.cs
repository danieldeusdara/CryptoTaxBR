namespace CryptoTaxBR.Domain.Accounting;

public enum CostBasisStatus
{
    Known = 1,
    Estimated = 2,
    Unknown = 3,
    NeedsReview = 4,
}