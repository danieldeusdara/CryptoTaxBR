using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Features.Blockchain;
using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Tax;
using CryptoTaxBR.Domain.Networks;
using CryptoTaxBR.Domain.Transactions;
using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Application.Tests.Blockchain;

public sealed class SyncWalletTransactionsHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private const string Watched = "0x1111111111111111111111111111111111111111";
    private const string Counterparty = "0x2222222222222222222222222222222222222222";

    [Fact]
    public async Task Sync_imports_ether_once_and_skips_the_same_row_on_the_next_run()
    {
        var ethereum = Ethereum();
        var solana = Network.Create(
            Guid.NewGuid(),
            "Solana",
            NetworkKey.Create("solana-mainnet"),
            NetworkFamily.Solana,
            chainId: null,
            explorerBaseUrl: null);
        var ownerId = Guid.NewGuid();
        var wallet = Wallet.Create(
            Guid.NewGuid(),
            ownerId,
            "Carteira",
            WalletType.Software,
            providerLabel: null,
            isOwnedByUser: true,
            Now);
        wallet.AddAddress(Guid.NewGuid(), ethereum, Watched, addressLabel: null, isOwnedByUser: true);
        wallet.AddAddress(Guid.NewGuid(), solana, "SolanaAddress111", addressLabel: null, isOwnedByUser: true);

        var store = new Store();
        var explorer = new FakeExplorer(
            new ExplorerAddressRead(
                [
                    NativeIncoming(),
                ],
                HasMore: false,
                NextCursor: "v1|100|n:11:1:10|t:0:1:-1"));
        var handler = CreateHandler(wallet, [ethereum, solana], store, explorer);

        var first = await handler.HandleAsync(new SyncWalletTransactionsCommand(ownerId, wallet.Id), CancellationToken.None);
        var second = await handler.HandleAsync(new SyncWalletTransactionsCommand(ownerId, wallet.Id), CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.Equal(1, first.Value!.AddressesSynced);
        Assert.Equal(1, first.Value.AddressesSkipped);
        Assert.Equal(1, first.Value.TransactionsCreated);
        Assert.Contains("ethereum-mainnet", first.Value.Messages[0], StringComparison.Ordinal);

        var transaction = Assert.Single(store.Transactions);
        Assert.Equal(TransactionType.Deposit, transaction.TransactionType);
        Assert.Equal("0xabc", transaction.TransactionHash);
        Assert.Equal(ethereum.Id, transaction.NetworkId);
        Assert.Equal(wallet.Id, transaction.AccountId);
        Assert.Equal(TaxCustodyScope.Blockchain, wallet.TaxCustodyScope);
        var leg = Assert.Single(transaction.Legs);
        Assert.Equal(LegDirection.In, leg.Direction);
        Assert.Equal(1m, leg.Quantity);
        Assert.Equal("ETH", Assert.Single(store.Assets).Symbol);

        var ethereumAddress = Assert.Single(wallet.Addresses, address => address.NetworkId == ethereum.Id);
        Assert.Equal("v1|100|n:11:1:10|t:0:1:-1", ethereumAddress.SyncCursor);

        Assert.True(second.IsSuccess);
        Assert.Equal(0, second.Value!.TransactionsCreated);
        Assert.Equal(1, second.Value.Duplicates);
        Assert.Single(store.Transactions);
    }

    [Fact]
    public async Task Explorer_failure_does_not_advance_the_cursor()
    {
        var ethereum = Ethereum();
        var ownerId = Guid.NewGuid();
        var wallet = Wallet.Create(
            Guid.NewGuid(),
            ownerId,
            "Carteira",
            WalletType.Software,
            providerLabel: null,
            isOwnedByUser: true,
            Now);
        wallet.AddAddress(Guid.NewGuid(), ethereum, Watched, addressLabel: null, isOwnedByUser: true);
        var explorer = new FakeExplorer(read: null, new BlockchainExplorerException("ExplorerApiKeyMissing", "chave ausente"));
        var handler = CreateHandler(wallet, [ethereum], new Store(), explorer);

        var result = await handler.HandleAsync(new SyncWalletTransactionsCommand(ownerId, wallet.Id), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("ExplorerApiKeyMissing", result.Error!.Code);
        Assert.Null(Assert.Single(wallet.Addresses).SyncCursor);
    }

    private static SyncWalletTransactionsHandler CreateHandler(
        Wallet wallet,
        IReadOnlyList<Network> networks,
        Store store,
        FakeExplorer explorer) =>
        new(
            new WalletRepository(wallet),
            new NetworkRepository(networks),
            new AssetRepository(store),
            new ImportBatchRepository(),
            new RawSourceRepository(store),
            new TransactionRepository(store),
            new UnitOfWork(store),
            [explorer],
            new FixedTime());

    private static Network Ethereum() =>
        Network.Create(
            Guid.NewGuid(),
            "Ethereum",
            NetworkKey.Create("ethereum-mainnet"),
            NetworkFamily.Evm,
            1,
            "https://etherscan.io");

    private static ExplorerRawTransaction NativeIncoming() =>
        new(
            "0xABC",
            BlockNumber: 10,
            DateTimeOffset.FromUnixTimeSeconds(1_700_000_000),
            Counterparty,
            Watched,
            ExplorerMovementKind.Native,
            "eth",
            "ETH",
            "Ether",
            "1000000000000000000",
            18,
            FeeRaw: null,
            FeeDecimals: null,
            TokenContract: null,
            EventIndex: null,
            Succeeded: true,
            RawJson: """{"hash":"0xabc"}""");

    private sealed class Store
    {
        public List<Transaction> Transactions { get; } = [];

        public List<Asset> Assets { get; } = [];

        public List<RawSourceRecord> Records { get; } = [];

        public HashSet<string> CommittedFingerprints { get; } = new(StringComparer.Ordinal);
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class FakeExplorer(ExplorerAddressRead? read, BlockchainExplorerException? error = null) : IBlockchainExplorerClient
    {
        public string NetworkKey => BlockchainNetworks.EthereumMainnet;

        public long ChainId => 1;

        public Task<ExplorerAddressRead> ReadAddressAsync(
            string address,
            string? syncCursor,
            CancellationToken cancellationToken)
        {
            if (error is not null)
            {
                throw error;
            }

            return Task.FromResult(read!);
        }
    }

    private sealed class WalletRepository(Wallet wallet) : IWalletRepository
    {
        public Task<Wallet?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(id == wallet.Id ? wallet : null);

        public Task UpdateAsync(Wallet item, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IReadOnlyList<Wallet>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> AddressExistsOnNetworkAsync(Guid networkId, string normalizedAddress, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task AddAsync(Wallet item, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class NetworkRepository(IReadOnlyList<Network> networks) : INetworkRepository
    {
        public Task<Network?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(networks.FirstOrDefault(network => network.Id == id));

        public Task<Network?> GetByKeyAsync(NetworkKey networkKey, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Network>> ListAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task AddAsync(Network network, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task UpdateAsync(Network network, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class AssetRepository(Store store) : IAssetRepository
    {
        public Task<Asset?> GetByCanonicalKeyAsync(CanonicalKey canonicalKey, CancellationToken cancellationToken) =>
            Task.FromResult(store.Assets.FirstOrDefault(asset => asset.CanonicalKey == canonicalKey));

        public Task AddAsync(Asset asset, CancellationToken cancellationToken)
        {
            store.Assets.Add(asset);
            return Task.CompletedTask;
        }

        public Task<Asset?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Asset>> ListAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task UpdateAsync(Asset asset, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class ImportBatchRepository : IImportBatchRepository
    {
        public Task AddAsync(ImportBatch batch, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<ImportBatch?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ImportBatch?> GetByIdForOwnerAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task UpdateAsync(ImportBatch batch, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class RawSourceRepository(Store store) : IRawSourceRecordRepository
    {
        public Task<bool> ExistsCommittedSourceRecordAsync(
            Guid ownerId,
            string sourceKey,
            string sourceRecordId,
            CancellationToken cancellationToken) =>
            Task.FromResult(store.CommittedFingerprints.Contains(sourceRecordId));

        public Task AddRangeAsync(IEnumerable<RawSourceRecord> records, CancellationToken cancellationToken)
        {
            store.Records.AddRange(records);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<RawSourceRecord>> ListByBatchAsync(Guid importBatchId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<RawSourceRecord>> ListByBatchForUpdateAsync(Guid importBatchId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task UpdateRangeAsync(IEnumerable<RawSourceRecord> records, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class TransactionRepository(Store store) : ITransactionRepository
    {
        public Task AddRangeAsync(IEnumerable<Transaction> transactions, CancellationToken cancellationToken)
        {
            store.Transactions.AddRange(transactions);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsByImportBatchAsync(Guid importBatchId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<OwnTransferLegCandidate>> ListOwnTransferLegCandidatesAsync(Guid ownerId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Transaction>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Transaction>> GetByIdsAsync(Guid ownerId, IReadOnlyCollection<Guid> transactionIds, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Transaction?> GetByIdForOwnerForUpdateAsync(Guid ownerId, Guid transactionId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class UnitOfWork(Store store) : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            foreach (var record in store.Records)
            {
                if (record.ProcessingStatus == RawSourceProcessingStatus.Committed
                    && record.SourceRecordId is not null)
                {
                    store.CommittedFingerprints.Add(record.SourceRecordId);
                }
            }

            return Task.CompletedTask;
        }
    }
}
