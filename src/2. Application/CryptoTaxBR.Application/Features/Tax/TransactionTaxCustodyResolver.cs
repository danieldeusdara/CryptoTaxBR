using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Tax;
using CryptoTaxBR.Domain.Transactions;
using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Application.Features.Tax;

public static class TransactionTaxCustodyResolver
{
    public static TaxCustodyClassificationResult Classify(
        Transaction transaction,
        IReadOnlyDictionary<Guid, Wallet> walletsById,
        IReadOnlyDictionary<Guid, ImportBatch> batchesById,
        TaxCustodyClassificationPolicy? policy = null)
    {
        policy ??= TaxCustodyClassificationPolicy.Default;

        Wallet? wallet = null;
        if (transaction.AccountId is Guid accountId)
        {
            walletsById.TryGetValue(accountId, out wallet);
        }

        ImportBatch? batch = null;
        if (transaction.ImportBatchId is Guid batchId)
        {
            batchesById.TryGetValue(batchId, out batch);
        }

        return DisposalTaxCustodyClassifier.Classify(transaction, batch, wallet, policy);
    }
}