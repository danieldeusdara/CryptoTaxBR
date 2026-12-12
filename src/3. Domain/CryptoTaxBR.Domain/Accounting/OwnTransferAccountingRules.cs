using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Domain.Accounting;

public static class OwnTransferAccountingRules
{
    public static bool SkipsDisposal(Transaction transaction) => transaction.IsOwnTransfer;
}