using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Application.Features.Transactions;
using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Tests.Transactions;

public sealed class UpdateTransactionLegValueBrlHandlerTests
{
    [Fact]
    public async Task HandleAsync_persists_manual_value_on_crypto_leg()
    {
        var ownerId = Guid.NewGuid();
        var btcId = Guid.NewGuid();
        var legId = Guid.NewGuid();
        var transaction = CreateTradeWithLeg(ownerId, btcId, legId);
        var store = new Store(transaction, CreateBtc(btcId));
        var handler = new UpdateTransactionLegValueBrlHandler(
            new TransactionRepository(store),
            new AssetRepository(store),
            new UnitOfWork(store));

        var result = await handler.HandleAsync(
            new UpdateTransactionLegValueBrlCommand(ownerId, transaction.Id, legId, 2_500.75m),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2_500.75m, transaction.Legs.Single().ValueBrl);
        Assert.Equal(ValuationStatus.Manual, transaction.Legs.Single().ValuationStatus);
        Assert.True(transaction.IsUserAdjusted);
        Assert.Equal(1, store.SaveCount);
    }

    [Fact]
    public async Task HandleAsync_rejects_non_positive_value()
    {
        var ownerId = Guid.NewGuid();
        var btcId = Guid.NewGuid();
        var legId = Guid.NewGuid();
        var transaction = CreateTradeWithLeg(ownerId, btcId, legId);
        var store = new Store(transaction, CreateBtc(btcId));
        var handler = new UpdateTransactionLegValueBrlHandler(
            new TransactionRepository(store),
            new AssetRepository(store),
            new UnitOfWork(store));

        var result = await handler.HandleAsync(
            new UpdateTransactionLegValueBrlCommand(ownerId, transaction.Id, legId, 0m),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("ValueBrlInvalid", result.Error?.Code);
    }

    private static Transaction CreateTradeWithLeg(Guid ownerId, Guid btcId, Guid legId)
    {
        var now = DateTimeOffset.UtcNow;
        var transaction = Transaction.CreateFromImport(
            Guid.NewGuid(),
            ownerId,
            Guid.NewGuid(),
            null,
            "ext",
            TransactionType.Trade,
            now,
            now,
            TransactionStatus.Normalized,
            null);
        transaction.AddLeg(legId, btcId, LegDirection.Out, 1m);
        return transaction;
    }

    private static Asset CreateBtc(Guid id) =>
        Asset.CreateExchangeAsset(id, "binance", "BTC", "Bitcoin", "BTC", 8, "test", DateTimeOffset.UtcNow);

    private sealed class Store
    {
        public Store(Transaction transaction, Asset btc)
        {
            Transaction = transaction;
            Btc = btc;
        }

        public Transaction Transaction { get; }

        public Asset Btc { get; }

        public int SaveCount { get; private set; }

        public void Save() => SaveCount++;
    }

    private sealed class TransactionRepository(Store store) : ITransactionRepository
    {
        public Task<Transaction?> GetByIdForOwnerForUpdateAsync(
            Guid ownerId,
            Guid transactionId,
            CancellationToken cancellationToken) =>
            Task.FromResult<Transaction?>(
                store.Transaction.OwnerId == ownerId && store.Transaction.Id == transactionId
                    ? store.Transaction
                    : null);

        public Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task<bool> ExistsByImportBatchAsync(Guid importBatchId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task AddRangeAsync(IEnumerable<Transaction> transactions, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<OwnTransferLegCandidate>> ListOwnTransferLegCandidatesAsync(
            Guid ownerId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Transaction>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Transaction>> GetByIdsAsync(
            Guid ownerId,
            IReadOnlyCollection<Guid> transactionIds,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class AssetRepository(Store store) : IAssetRepository
    {
        public Task<IReadOnlyList<Asset>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Asset>>([store.Btc]);

        public Task<Asset?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Asset?> GetByCanonicalKeyAsync(CanonicalKey canonicalKey, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task AddAsync(Asset asset, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task UpdateAsync(Asset asset, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class UnitOfWork(Store store) : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            store.Save();
            return Task.CompletedTask;
        }
    }
}