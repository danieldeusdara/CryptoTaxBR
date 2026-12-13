using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Networks;
using CryptoTaxBR.Domain.Transactions;
using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Application.Features.Blockchain;

public sealed class SyncWalletTransactionsHandler(
    IWalletRepository wallets,
    INetworkRepository networks,
    IAssetRepository assets,
    IImportBatchRepository batches,
    IRawSourceRecordRepository rawRecords,
    ITransactionRepository transactions,
    IUnitOfWork unitOfWork,
    IEnumerable<IBlockchainExplorerClient> explorers,
    TimeProvider timeProvider)
{
    private const string ParserVersion = "1.0.0";

    private readonly BlockchainTransactionNormalizer _normalizer = new();

    public Task<Result<SyncWalletTransactionsResponse>> HandleAsync(
        SyncWalletTransactionsCommand command,
        CancellationToken cancellationToken) =>
        Result<SyncWalletTransactionsResponse>.CatchDomainAsync(() => HandleCoreAsync(command, cancellationToken));

    private async Task<Result<SyncWalletTransactionsResponse>> HandleCoreAsync(
        SyncWalletTransactionsCommand command,
        CancellationToken cancellationToken)
    {
        var wallet = await wallets.GetByIdAsync(command.WalletId, cancellationToken);
        if (wallet is null || wallet.OwnerId != command.OwnerId)
        {
            return Result<SyncWalletTransactionsResponse>.Failure(
                "WalletNotFound",
                "Carteira não encontrada.");
        }

        if (wallet.Addresses.Count == 0)
        {
            return Result<SyncWalletTransactionsResponse>.Failure(
                "WalletHasNoAddress",
                "A carteira não tem endereços públicos para sincronizar.");
        }

        wallet.ApplyDefaultTaxCustodyScopeForBlockchainSync();

        var messages = new List<string>();
        var skipped = 0;
        var prepared = new List<PreparedAddress>();
        foreach (var address in wallet.Addresses)
        {
            var network = await networks.GetByIdAsync(address.NetworkId, cancellationToken);
            if (network is null || !network.IsActive)
            {
                skipped++;
                messages.Add($"O endereço {address.Address.Value} está em uma rede inativa ou ausente.");
                continue;
            }

            var client = explorers.FirstOrDefault(item =>
                string.Equals(item.NetworkKey, network.NetworkKey.Value, StringComparison.Ordinal));
            if (client is null)
            {
                skipped++;
                messages.Add(
                    $"O endereço {address.Address.Value} na rede {network.Name} não foi sincronizado. Leitura pública disponível: {BlockchainNetworks.EthereumMainnet}, {BlockchainNetworks.PolygonMainnet}, {BlockchainNetworks.ArbitrumMainnet}, {BlockchainNetworks.AvalancheMainnet}, {BlockchainNetworks.SolanaMainnet}, {BlockchainNetworks.BitcoinMainnet} e {BlockchainNetworks.NearMainnet}.");
                continue;
            }

            if (network.ChainId is long chainId && chainId != client.ChainId)
            {
                skipped++;
                messages.Add(
                    $"O endereço {address.Address.Value} está na chain {chainId}, e o explorer está configurado para a chain {client.ChainId}.");
                continue;
            }

            prepared.Add(new PreparedAddress(address, network, client));
        }

        if (prepared.Count == 0)
        {
            return Result<SyncWalletTransactionsResponse>.Failure(
                "ExplorerNetworkUnsupported",
                string.Join(' ', messages));
        }

        var reads = new List<AddressRead>();
        try
        {
            foreach (var item in prepared)
            {
                try
                {
                    var read = await item.Client.ReadAddressAsync(
                        item.Address.Address.Value,
                        item.Address.SyncCursor,
                        cancellationToken);
                    reads.Add(new AddressRead(item.Address, item.Network, read));
                }
                catch (BlockchainExplorerException exception) when (exception.Code == "SyncCursorInvalid")
                {
                    skipped++;
                    messages.Add(exception.Message);
                }
            }
        }
        catch (BlockchainExplorerException exception)
        {
            return Result<SyncWalletTransactionsResponse>.Failure(exception.Code, exception.Message);
        }

        if (reads.Count == 0)
        {
            return Result<SyncWalletTransactionsResponse>.Failure(
                "SyncCursorInvalid",
                string.Join(' ', messages));
        }

        var now = timeProvider.GetUtcNow();
        foreach (var read in reads)
        {
            read.Address.RecordSync(now, read.Read.NextCursor);
        }

        var hasMore = reads.Any(read => read.Read.HasMore);
        if (hasMore)
        {
            messages.Add("Há transações além do limite desta sincronização. Sincronize de novo para continuar.");
        }

        var rows = new List<NormalizedRow>();
        foreach (var read in reads)
        {
            foreach (var raw in read.Read.Transactions)
            {
                var normalized = _normalizer.Normalize(
                    raw,
                    read.Address.Address.Value,
                    read.Network.NetworkKey.Value);
                rows.Add(new NormalizedRow(read.Network, raw, normalized));
            }
        }

        if (rows.Count == 0)
        {
            await wallets.UpdateAsync(wallet, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<SyncWalletTransactionsResponse>.Success(
                new SyncWalletTransactionsResponse(
                    ImportBatchId: null,
                    reads.Count,
                    skipped,
                    TransactionsCreated: 0,
                    Duplicates: 0,
                    NeedsReview: 0,
                    Ignored: 0,
                    hasMore,
                    messages));
        }

        var assetResolver = new ChainAssetResolver(assets, timeProvider);
        var batchesCreated = new List<ImportBatch>();
        var allRecords = new List<RawSourceRecord>();
        var domainTransactions = new List<Transaction>();
        var duplicates = 0;
        var ignored = 0;
        var needsReview = 0;

        foreach (var group in rows.GroupBy(row => row.Network.NetworkKey.Value, StringComparer.Ordinal))
        {
            var sourceKey = BlockchainSourceKeys.ForNetworkKey(group.Key);
            var batch = ImportBatch.Create(
                Guid.NewGuid(),
                wallet.OwnerId,
                ImportSourceType.WalletProvider,
                sourceKey,
                ParserVersion,
                accountId: wallet.Id,
                originalFileName: null,
                fileHash: null,
                now);
            batch.MarkParsing(now);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var records = new List<RawSourceRecord>();
            var rowNumber = 0;
            var groupNeedsReview = 0;

            foreach (var row in group)
            {
                var fingerprint = row.Normalized.SourceFingerprint;
                if (!seen.Add(fingerprint))
                {
                    duplicates++;
                    continue;
                }

                rowNumber++;
                var payloadJson = string.IsNullOrWhiteSpace(row.Raw.RawJson) ? "{}" : row.Raw.RawJson;
                var record = RawSourceRecord.Create(
                    Guid.NewGuid(),
                    batch.Id,
                    fingerprint,
                    rowNumber,
                    payloadJson,
                    PayloadHash(fingerprint, payloadJson),
                    now,
                    RawSourceProcessingStatus.Valid,
                    errorCode: null,
                    errorMessage: null);

                if (await rawRecords.ExistsCommittedSourceRecordAsync(
                        wallet.OwnerId,
                        sourceKey,
                        fingerprint,
                        cancellationToken))
                {
                    record.MarkDuplicate("Transação já importada para este titular.");
                    records.Add(record);
                    duplicates++;
                    continue;
                }

                record.MarkCommitted();
                records.Add(record);

                if (row.Normalized.Drafts.Count == 0)
                {
                    ignored++;
                    continue;
                }

                foreach (var draft in row.Normalized.Drafts)
                {
                    var transaction = Transaction.CreateFromBlockchain(
                        Guid.NewGuid(),
                        wallet.OwnerId,
                        batch.Id,
                        fingerprint,
                        row.Network.Id,
                        draft.ExternalId,
                        draft.TransactionHash,
                        draft.EventIndex,
                        draft.TransactionType,
                        draft.OccurredAt,
                        now,
                        draft.Status,
                        draft.Description,
                        accountId: wallet.Id);

                    if (draft.Leg is { } leg)
                    {
                        var asset = await assetResolver.ResolveAsync(row.Network, leg, cancellationToken);
                        transaction.AddLeg(
                            Guid.NewGuid(),
                            asset.Id,
                            leg.Direction,
                            leg.Quantity,
                            valueBrl: null,
                            ValuationStatus.Unknown,
                            leg.Notes);
                    }

                    if (draft.Status == TransactionStatus.NeedsReview)
                    {
                        groupNeedsReview++;
                        needsReview++;
                    }

                    domainTransactions.Add(transaction);
                }
            }

            if (records.Count == 0)
            {
                continue;
            }

            var imported = records.Count(record => record.ProcessingStatus == RawSourceProcessingStatus.Committed);
            var summary = JsonSerializer.Serialize(new
            {
                walletId = wallet.Id,
                networkKey = group.Key,
                addresses = reads.Select(read => read.Address.Address.Value).ToArray(),
                hasMore,
            });
            var batchDuplicates = records.Count(record =>
                record.ProcessingStatus == RawSourceProcessingStatus.Duplicate);
            batch.MarkPreview(records.Count, errorCount: 0, groupNeedsReview, summary);
            batch.MarkCommitted(now, imported, batchDuplicates, errorCount: 0);
            batchesCreated.Add(batch);
            allRecords.AddRange(records);
        }

        foreach (var batch in batchesCreated)
        {
            await batches.AddAsync(batch, cancellationToken);
        }

        if (allRecords.Count > 0)
        {
            await rawRecords.AddRangeAsync(allRecords, cancellationToken);
            await transactions.AddRangeAsync(domainTransactions, cancellationToken);
        }

        await wallets.UpdateAsync(wallet, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (domainTransactions.Count > 0)
        {
            messages.Add(
                "Novas transações foram importadas. Recalcule a contabilidade e o resumo mensal fiscal para atualizar alienações e impostos.");
        }

        return Result<SyncWalletTransactionsResponse>.Success(
            new SyncWalletTransactionsResponse(
                batchesCreated.Count == 1 ? batchesCreated[0].Id : null,
                reads.Count,
                skipped,
                domainTransactions.Count,
                duplicates,
                needsReview,
                ignored,
                hasMore,
                messages));
    }

    private static string PayloadHash(string fingerprint, string payloadJson)
    {
        var payload = fingerprint + "\n" + payloadJson;
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }

    private sealed record PreparedAddress(WalletAddress Address, Network Network, IBlockchainExplorerClient Client);

    private sealed record AddressRead(WalletAddress Address, Network Network, ExplorerAddressRead Read);

    private sealed record NormalizedRow(Network Network, ExplorerRawTransaction Raw, ChainNormalizationResult Normalized);
}
