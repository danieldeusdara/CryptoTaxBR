using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Application.Features.Blockchain;
using Microsoft.Extensions.Options;

namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// Read-only NearBlocks account history for NEAR mainnet (native TRANSFER + FT TRANSFER). Public data only.
/// </summary>
public sealed class NearExplorerClient(HttpClient httpClient, IOptions<NearOptions> options)
    : IBlockchainExplorerClient
{
    public string NetworkKey => BlockchainNetworks.NearMainnet;

    public long ChainId => options.Value.ChainId;

    public async Task<ExplorerAddressRead> ReadAddressAsync(
        string address,
        string? syncCursor,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        EnsureValid(settings);
        var cursor = ResolveCursor(syncCursor, settings.PageSize);

        var native = await ReadStreamAsync(
            settings,
            address,
            cursor.NativeCursor,
            "txns-only",
            NearBlocksResponseReader.ReadNativeTransactions,
            cancellationToken);
        var ft = await ReadStreamAsync(
            settings,
            address,
            cursor.FtCursor,
            "ft-txns",
            NearBlocksResponseReader.ReadFtTransactions,
            cancellationToken);

        var transactions = new List<ExplorerRawTransaction>(native.Items.Count + ft.Items.Count);
        transactions.AddRange(native.Items);
        transactions.AddRange(ft.Items);
        var next = new NearSyncCursor(settings.PageSize, native.NextCursor, ft.NextCursor);
        return new ExplorerAddressRead(transactions, native.HasMore || ft.HasMore, next.Format());
    }

    private async Task<StreamRead> ReadStreamAsync(
        NearOptions settings,
        string account,
        string? startCursor,
        string endpointSuffix,
        Func<string, NearBlocksPage> parse,
        CancellationToken cancellationToken)
    {
        var items = new List<ExplorerRawTransaction>();
        var cursor = startCursor;
        var pagesFetched = 0;
        while (pagesFetched < settings.MaxPages)
        {
            var page = await FetchPageAsync(settings, account, endpointSuffix, cursor, cancellationToken);
            var parsed = parse(page.Body);
            if (parsed.ErrorMessage is not null)
            {
                throw new BlockchainExplorerException(
                    "ExplorerResponseRejected",
                    Redact(parsed.ErrorMessage, settings.ApiKey));
            }

            items.AddRange(parsed.Transactions);
            pagesFetched++;
            cursor = parsed.NextCursor;

            if (parsed.SourceItemCount < settings.PageSize)
            {
                return new StreamRead(items, cursor, HasMore: false);
            }

            if (string.IsNullOrWhiteSpace(cursor))
            {
                return new StreamRead(items, cursor, HasMore: false);
            }
        }

        return new StreamRead(items, cursor, HasMore: true);
    }

    private async Task<PagePayload> FetchPageAsync(
        NearOptions settings,
        string account,
        string endpointSuffix,
        string? cursor,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                BuildUri(settings, account, endpointSuffix, cursor));
            if (!string.IsNullOrWhiteSpace(settings.ApiKey))
            {
                request.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", settings.ApiKey);
            }

            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new BlockchainExplorerException(
                    "ExplorerRequestFailed",
                    $"NearBlocks retornou HTTP {(int)response.StatusCode}.");
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            return new PagePayload(body);
        }
        catch (BlockchainExplorerException)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            throw new BlockchainExplorerException(
                "ExplorerRequestFailed",
                "Falha ao consultar o NearBlocks.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BlockchainExplorerException(
                "ExplorerTimeout",
                "Tempo esgotado ao consultar o NearBlocks.");
        }
    }

    private static Uri BuildUri(NearOptions settings, string account, string endpointSuffix, string? cursor)
    {
        var basePath = settings.BaseUrl.TrimEnd('/');
        var query = string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"per_page={settings.PageSize}&order=asc");
        if (!string.IsNullOrWhiteSpace(cursor))
        {
            query += "&cursor=" + Uri.EscapeDataString(cursor);
        }

        return new Uri($"{basePath}/v1/account/{Uri.EscapeDataString(account)}/{endpointSuffix}?{query}");
    }

    private static NearSyncCursor ResolveCursor(string? syncCursor, int pageSize)
    {
        if (string.IsNullOrWhiteSpace(syncCursor))
        {
            return NearSyncCursor.Initial(pageSize);
        }

        if (!NearSyncCursor.TryParse(syncCursor, pageSize, out var cursor))
        {
            throw new BlockchainExplorerException(
                "SyncCursorInvalid",
                "O cursor de sincronização deste endereço não é reconhecido.");
        }

        return cursor;
    }

    private static void EnsureValid(NearOptions settings)
    {
        if (settings.PageSize is < 1 or > 250)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "Blockchain:Near:PageSize deve estar entre 1 e 250.");
        }

        if (settings.MaxPages is < 1 or > 20)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "Blockchain:Near:MaxPages deve estar entre 1 e 20.");
        }

        if (!Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "Blockchain:Near:BaseUrl deve ser um endereço https.");
        }
    }

    private static string Redact(string message, string apiKey)
    {
        var text = string.IsNullOrEmpty(apiKey)
            ? message
            : message.Replace(apiKey, "[redacted]", StringComparison.Ordinal);
        return text.Length <= 300 ? text : text[..300];
    }

    private sealed record PagePayload(string Body);

    private sealed record StreamRead(
        IReadOnlyList<ExplorerRawTransaction> Items,
        string? NextCursor,
        bool HasMore);
}