using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Application.Features.Blockchain;
using Microsoft.Extensions.Options;

namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// Read-only Esplora API (Blockstream / Mempool.space) for Bitcoin mainnet. No wallet keys; public data only.
/// </summary>
public sealed class BlockstreamExplorerClient(HttpClient httpClient, IOptions<BlockstreamOptions> options)
    : IBlockchainExplorerClient
{
    private const int EsploraMaxPageSize = 25;

    public string NetworkKey => BlockchainNetworks.BitcoinMainnet;

    public long ChainId => options.Value.ChainId;

    public async Task<ExplorerAddressRead> ReadAddressAsync(
        string address,
        string? syncCursor,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        EnsureValid(settings);
        var effectivePageSize = Math.Min(settings.PageSize, EsploraMaxPageSize);
        var cursor = ResolveCursor(syncCursor, effectivePageSize);

        var items = new List<ExplorerRawTransaction>();
        var phase = cursor.Phase;
        var anchorTxid = cursor.Txid;
        var pagesFetched = 0;
        string? oldestThisRun = null;
        string? newestThisRun = null;

        while (pagesFetched < settings.MaxPages)
        {
            var page = await FetchPageAsync(settings, address, phase, anchorTxid, cancellationToken);
            items.AddRange(page.Transactions);
            pagesFetched++;

            if (page.SourceTransactionCount == 0)
            {
                if (phase == BlockstreamSyncPhase.Backfill)
                {
                    phase = BlockstreamSyncPhase.Tail;
                    anchorTxid = newestThisRun ?? anchorTxid;
                }

                var done = new BlockstreamSyncCursor(effectivePageSize, phase, anchorTxid);
                return new ExplorerAddressRead(items, HasMore: false, done.Format());
            }

            if (phase == BlockstreamSyncPhase.Backfill)
            {
                newestThisRun ??= page.NewestTxid;
                oldestThisRun = page.OldestTxid ?? oldestThisRun;
            }
            else
            {
                newestThisRun = page.NewestTxid ?? newestThisRun;
            }

            var pageFull = page.SourceTransactionCount >= effectivePageSize;
            if (!pageFull)
            {
                if (phase == BlockstreamSyncPhase.Backfill)
                {
                    phase = BlockstreamSyncPhase.Tail;
                    anchorTxid = newestThisRun ?? page.NewestTxid ?? anchorTxid;
                    var finished = new BlockstreamSyncCursor(effectivePageSize, phase, anchorTxid);
                    return new ExplorerAddressRead(items, HasMore: false, finished.Format());
                }

                var tailDone = new BlockstreamSyncCursor(effectivePageSize, BlockstreamSyncPhase.Tail, newestThisRun ?? anchorTxid);
                return new ExplorerAddressRead(items, HasMore: false, tailDone.Format());
            }

            if (phase == BlockstreamSyncPhase.Backfill)
            {
                anchorTxid = page.OldestTxid ?? anchorTxid;
            }
            else
            {
                anchorTxid = page.NewestTxid ?? anchorTxid;
            }
        }

        var truncated = new BlockstreamSyncCursor(effectivePageSize, phase, anchorTxid);
        return new ExplorerAddressRead(items, HasMore: true, truncated.Format());
    }

    private async Task<BlockstreamPage> FetchPageAsync(
        BlockstreamOptions settings,
        string address,
        BlockstreamSyncPhase phase,
        string? txid,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(
                BuildUri(settings, address, phase, txid),
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new BlockchainExplorerException(
                    "ExplorerRequestFailed",
                    $"Explorer Bitcoin retornou HTTP {(int)response.StatusCode}.");
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var parsed = BlockstreamResponseReader.Read(body, address);
            if (parsed.ErrorMessage is not null)
            {
                throw new BlockchainExplorerException(
                    "ExplorerResponseRejected",
                    parsed.ErrorMessage);
            }

            return SortAscending(parsed);
        }
        catch (BlockchainExplorerException)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            throw new BlockchainExplorerException(
                "ExplorerRequestFailed",
                "Falha ao consultar o explorer Bitcoin.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BlockchainExplorerException(
                "ExplorerTimeout",
                "Tempo esgotado ao consultar o explorer Bitcoin.");
        }
        catch (System.Text.Json.JsonException)
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                "Resposta do explorer Bitcoin não pôde ser lida.");
        }
    }

    private static BlockstreamPage SortAscending(BlockstreamPage page)
    {
        if (page.Transactions.Count <= 1)
        {
            return page;
        }

        var ordered = page.Transactions
            .OrderBy(row => row.BlockNumber)
            .ThenBy(row => row.Hash, StringComparer.Ordinal)
            .ThenBy(row => row.EventIndex ?? 0)
            .ToList();
        return page with { Transactions = ordered };
    }

    private static Uri BuildUri(
        BlockstreamOptions settings,
        string address,
        BlockstreamSyncPhase phase,
        string? txid)
    {
        var basePath = settings.BaseUrl.TrimEnd('/');
        var escaped = Uri.EscapeDataString(address);
        if (phase == BlockstreamSyncPhase.Tail)
        {
            if (string.IsNullOrWhiteSpace(txid))
            {
                return new Uri($"{basePath}/address/{escaped}/txs/chain");
            }

            return new Uri($"{basePath}/address/{escaped}/txs/chain/{Uri.EscapeDataString(txid)}");
        }

        if (string.IsNullOrWhiteSpace(txid))
        {
            return new Uri($"{basePath}/address/{escaped}/txs");
        }

        return new Uri($"{basePath}/address/{escaped}/txs/{Uri.EscapeDataString(txid)}");
    }

    private static BlockstreamSyncCursor ResolveCursor(string? syncCursor, int pageSize)
    {
        if (string.IsNullOrWhiteSpace(syncCursor))
        {
            return BlockstreamSyncCursor.Initial(pageSize);
        }

        if (!BlockstreamSyncCursor.TryParse(syncCursor, pageSize, out var cursor))
        {
            throw new BlockchainExplorerException(
                "SyncCursorInvalid",
                "O cursor de sincronização deste endereço não é reconhecido.");
        }

        return cursor;
    }

    private static void EnsureValid(BlockstreamOptions settings)
    {
        if (settings.PageSize is < 1 or > EsploraMaxPageSize)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                $"Blockchain:Blockstream:PageSize deve estar entre 1 e {EsploraMaxPageSize}.");
        }

        if (settings.MaxPages is < 1 or > 20)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "Blockchain:Blockstream:MaxPages deve estar entre 1 e 20.");
        }

        if (!Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "Blockchain:Blockstream:BaseUrl deve ser um endereço https.");
        }
    }
}