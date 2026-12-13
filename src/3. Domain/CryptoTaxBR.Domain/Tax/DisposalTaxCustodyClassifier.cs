using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Transactions;
using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Domain.Tax;

/// <summary>
/// Classifica alienações para Nacional/Exterior e canal IN 2291.
/// Prioridade: escopo na carteira → origem da importação (ex.: Binance) → Nacional com aviso.
/// </summary>
public static class DisposalTaxCustodyClassifier
{
    private const string FallbackWarningPtBr =
        "Custódia fiscal assumida como Nacional. Defina o escopo na carteira ou confirme a origem da importação.";

    public static TaxCustodyClassificationResult Classify(
        Transaction transaction,
        ImportBatch? importBatch,
        Wallet? wallet,
        TaxCustodyClassificationPolicy? policy = null)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        policy ??= TaxCustodyClassificationPolicy.Default;

        if (wallet is not null && TaxCustodyScopeRules.IsWalletScopeConfigured(wallet.TaxCustodyScope))
        {
            return new TaxCustodyClassificationResult(
                wallet.TaxCustodyScope,
                TaxCustodyClassificationSource.WalletScope,
                null);
        }

        if (importBatch is not null
            && policy.BlockchainExplorerImportSourceKeys.Contains(importBatch.SourceKey))
        {
            return new TaxCustodyClassificationResult(
                TaxCustodyScope.Blockchain,
                TaxCustodyClassificationSource.BlockchainExplorerSync,
                null);
        }

        if (importBatch is not null
            && policy.ForeignExchangeImportSourceKeys.Contains(importBatch.SourceKey))
        {
            return new TaxCustodyClassificationResult(
                TaxCustodyScope.Exterior,
                TaxCustodyClassificationSource.ImportSource,
                null);
        }

        return new TaxCustodyClassificationResult(
            TaxCustodyScope.National,
            TaxCustodyClassificationSource.FallbackNational,
            FallbackWarningPtBr);
    }

    public static TaxCustodyScope ClassifyScope(
        Transaction transaction,
        ImportBatch? importBatch,
        Wallet? wallet,
        IReadOnlySet<string> foreignExchangeImportSourceKeys) =>
        Classify(
            transaction,
            importBatch,
            wallet,
            new TaxCustodyClassificationPolicy(foreignExchangeImportSourceKeys)).Scope;

    public static In2291CustodyChannel? ClassifyIn2291Channel(
        TaxCustodyScope classifiedScope,
        Transaction transaction,
        ImportBatch? importBatch,
        Wallet? wallet,
        TaxCustodyClassificationPolicy? policy = null)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        policy ??= TaxCustodyClassificationPolicy.Default;

        if (TaxCustodyScopeRules.ForMonthlyTaxAggregation(classifiedScope) != TaxCustodyScope.Exterior)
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
            && policy.BlockchainExplorerImportSourceKeys.Contains(importBatch.SourceKey))
        {
            return In2291CustodyChannel.Blockchain;
        }

        if (importBatch is not null
            && policy.ForeignExchangeImportSourceKeys.Contains(importBatch.SourceKey))
        {
            return In2291CustodyChannel.Exchange;
        }

        if (transaction.NetworkId is not null)
        {
            return In2291CustodyChannel.Blockchain;
        }

        return In2291CustodyChannel.Exchange;
    }

    public static In2291CustodyChannel? ClassifyIn2291Channel(
        TaxCustodyScope scope,
        Transaction transaction,
        ImportBatch? importBatch,
        Wallet? wallet,
        IReadOnlySet<string> foreignExchangeImportSourceKeys) =>
        ClassifyIn2291Channel(
            scope,
            transaction,
            importBatch,
            wallet,
            new TaxCustodyClassificationPolicy(foreignExchangeImportSourceKeys));
}