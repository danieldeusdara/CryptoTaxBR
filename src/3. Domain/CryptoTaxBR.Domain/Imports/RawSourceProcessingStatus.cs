namespace CryptoTaxBR.Domain.Imports;

public enum RawSourceProcessingStatus
{
    Pending = 1,
    Valid = 2,
    Invalid = 3,
    Duplicate = 4,
    Committed = 5,
}