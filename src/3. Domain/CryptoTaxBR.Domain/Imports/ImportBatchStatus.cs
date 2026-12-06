namespace CryptoTaxBR.Domain.Imports;

public enum ImportBatchStatus
{
    Created = 1,
    Parsing = 2,
    Preview = 3,
    Committed = 4,
    Failed = 5,
}