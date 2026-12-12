using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Transactions;
using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Domain.Tax;

/// <summary>
/// Classifica alienações para Nacional/Exterior e canal IN 2291 com critérios configuráveis.
/// </summary>
public static class DisposalTaxCustodyClassifier
{
    public static TaxCustodyScope ClassifyScope(
        Transaction transaction,
        ImportBatch? importBatch,
        Wallet? wallet,
        IReadOnlySet<string> foreignExchangeImportSourceKeys)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentNullException.ThrowIfNull(foreignExchangeImportSourceKeys);

        if (wallet?.TaxCustodyScope == TaxCustodyScope.Exterior)
        {
            return TaxCustodyScope.Exterior;
        }

        if (wallet?.TaxCustodyScope == TaxCustodyScope.National)
        {
            return TaxCustodyScope.National;
        }

        if (importBatch is not null
            && foreignExchangeImportSourceKeys.Contains(importBatch.SourceKey))
        {
            return TaxCustodyScope.Exterior;
        }

        return TaxCustodyScope.National;
    }

    public static In2291CustodyChannel? ClassifyIn2291Channel(
        TaxCustodyScope scope,
        Transaction transaction,
        ImportBatch? importBatch,
        Wallet? wallet,
        IReadOnlySet<string> foreignExchangeImportSourceKeys)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentNullException.ThrowIfNull(foreignExchangeImportSourceKeys);

        if (scope != TaxCustodyScope.Exterior)
        {
            return null;
        }

        if (wallet is { WalletType: WalletType.Hardware or WalletType.Software })
        {
            return In2291CustodyChannel.Blockchain;
        }

        if (wallet is { WalletType: WalletType.Custodial })
        {
            return In2291CustodyChannel.Exchange;
        }

        if (importBatch is not null
            && foreignExchangeImportSourceKeys.Contains(importBatch.SourceKey))
        {
            return In2291CustodyChannel.Exchange;
        }

        if (transaction.NetworkId is not null)
        {
            return In2291CustodyChannel.Blockchain;
        }

        return In2291CustodyChannel.Exchange;
    }
}