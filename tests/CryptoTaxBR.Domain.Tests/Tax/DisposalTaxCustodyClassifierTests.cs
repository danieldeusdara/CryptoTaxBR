using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Tax;
using CryptoTaxBR.Domain.Transactions;
using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Domain.Tests.Tax;

public sealed class DisposalTaxCustodyClassifierTests
{
    private static readonly Guid OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    [Fact]
    public void Wallet_exterior_scope_takes_priority_over_import()
    {
        var wallet = WalletWithScope(TaxCustodyScope.Exterior);
        var batch = BinanceBatch();
        var transaction = SampleTransaction(batch.Id);

        var result = DisposalTaxCustodyClassifier.Classify(transaction, batch, wallet);

        Assert.Equal(TaxCustodyScope.Exterior, result.Scope);
        Assert.Equal(TaxCustodyClassificationSource.WalletScope, result.Source);
    }

    [Fact]
    public void Wallet_blockchain_counts_as_national_in_monthly_aggregation()
    {
        var wallet = WalletWithScope(TaxCustodyScope.Blockchain);
        var transaction = SampleTransaction(null);

        var result = DisposalTaxCustodyClassifier.Classify(transaction, null, wallet);

        Assert.Equal(TaxCustodyScope.Blockchain, result.Scope);
        Assert.Equal(TaxCustodyScope.National, result.MonthlyTaxScope);
    }

    [Fact]
    public void Blockchain_explorer_import_without_wallet_scope_is_blockchain_national()
    {
        var wallet = WalletWithScope(TaxCustodyScope.Unspecified);
        var batch = BlockchainBatch();
        var transaction = SampleBlockchainTransaction(batch.Id);

        var result = DisposalTaxCustodyClassifier.Classify(transaction, batch, wallet);

        Assert.Equal(TaxCustodyScope.Blockchain, result.Scope);
        Assert.Equal(TaxCustodyScope.National, result.MonthlyTaxScope);
        Assert.Equal(TaxCustodyClassificationSource.BlockchainExplorerSync, result.Source);
    }

    [Fact]
    public void Binance_import_without_wallet_scope_is_exterior()
    {
        var wallet = WalletWithScope(TaxCustodyScope.Unspecified);
        var batch = BinanceBatch();
        var transaction = SampleTransaction(batch.Id);

        var result = DisposalTaxCustodyClassifier.Classify(transaction, batch, wallet);

        Assert.Equal(TaxCustodyScope.Exterior, result.Scope);
        Assert.Equal(TaxCustodyClassificationSource.ImportSource, result.Source);
    }

    [Fact]
    public void Fallback_national_emits_warning_when_scope_unknown()
    {
        var transaction = SampleTransaction(null);

        var result = DisposalTaxCustodyClassifier.Classify(transaction, null, null);

        Assert.Equal(TaxCustodyScope.National, result.Scope);
        Assert.Equal(TaxCustodyClassificationSource.FallbackNational, result.Source);
        Assert.NotNull(result.WarningMessage);
    }

    private static Wallet WalletWithScope(TaxCustodyScope scope) =>
        Wallet.Create(
            Guid.NewGuid(),
            OwnerId,
            "Test",
            WalletType.Software,
            null,
            true,
            Now,
            taxCustodyScope: scope);

    private static ImportBatch BinanceBatch() =>
        ImportBatch.Create(
            Guid.NewGuid(),
            OwnerId,
            ImportSourceType.ExchangeCsv,
            ForeignExchangeImportSourceKeys.BinanceSpotTrades,
            "test",
            null,
            null,
            null,
            Now);

    private static ImportBatch BlockchainBatch() =>
        ImportBatch.Create(
            Guid.NewGuid(),
            OwnerId,
            ImportSourceType.WalletProvider,
            BlockchainExplorerImportSourceKeys.EtherscanEthereumMainnet,
            "test",
            null,
            null,
            null,
            Now);

    private static Transaction SampleBlockchainTransaction(Guid batchId)
    {
        var networkId = Guid.NewGuid();
        return Transaction.CreateFromBlockchain(
            Guid.NewGuid(),
            OwnerId,
            batchId,
            "fp-1",
            networkId,
            "ext-1",
            "0xabc",
            eventIndex: 0,
            TransactionType.Withdrawal,
            Now,
            Now,
            TransactionStatus.Normalized,
            description: null,
            accountId: Guid.NewGuid());
    }

    private static Transaction SampleTransaction(Guid? batchId)
    {
        if (batchId is Guid batch)
        {
            return Transaction.CreateFromImport(
                Guid.NewGuid(),
                OwnerId,
                batch,
                "row-1",
                null,
                TransactionType.Trade,
                Now,
                Now,
                TransactionStatus.Normalized,
                null);
        }

        return Transaction.CreateFromImport(
            Guid.NewGuid(),
            OwnerId,
            Guid.NewGuid(),
            "row-1",
            null,
            TransactionType.Trade,
            Now,
            Now,
            TransactionStatus.Normalized,
            null);
    }
}