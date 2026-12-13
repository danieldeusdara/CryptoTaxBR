using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Application.Features.Blockchain;
using Microsoft.Extensions.Options;

namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// Public Etherscan read for Ethereum mainnet. The API key is an explorer credential, never a wallet key.
/// </summary>
public sealed class EtherscanExplorerClient(HttpClient httpClient, IOptions<EtherscanOptions> options)
    : IBlockchainExplorerClient
{
    public string NetworkKey => BlockchainNetworks.EthereumMainnet;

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
            cursor.Native,
            "txlist",
            address,
            ExplorerMovementKind.Native,
            cancellationToken);
        var tokens = await ReadStreamAsync(
            settings,
            cursor.Tokens,
            "tokentx",
            address,
            ExplorerMovementKind.Token,
            cancellationToken);

        var transactions = new List<ExplorerRawTransaction>(native.Items.Count + tokens.Items.Count);
        transactions.AddRange(native.Items);
        transactions.AddRange(tokens.Items);
        var next = new EtherscanSyncCursor(native.Next, tokens.Next, settings.PageSize);
        return new ExplorerAddressRead(transactions, native.HasMore || tokens.HasMore, next.Format());
    }

    private async Task<StreamRead> ReadStreamAsync(
        EtherscanOptions settings,
        EtherscanStreamCursor cursor,
        string action,
        string address,
        ExplorerMovementKind kind,
        CancellationToken cancellationToken)
    {
        var items = new List<ExplorerRawTransaction>();
        var page = cursor.Page;
        var pagesFetched = 0;
        while (pagesFetched < settings.MaxPages)
        {
            var batch = await FetchPageAsync(settings, action, address, cursor.StartBlock, page, kind, cancellationToken);
            items.AddRange(batch);
            pagesFetched++;
            if (batch.Count < settings.PageSize)
            {
                var done = EtherscanSyncCursor.Advance(
                    cursor,
                    items.Select(item => item.BlockNumber).ToArray(),
                    pagesFetched,
                    reachedEnd: true);
                return new StreamRead(items, done, HasMore: false);
            }

            page++;
        }

        var truncated = EtherscanSyncCursor.Advance(
            cursor,
            items.Select(item => item.BlockNumber).ToArray(),
            pagesFetched,
            reachedEnd: false);
        return new StreamRead(items, truncated, HasMore: true);
    }

    private async Task<IReadOnlyList<ExplorerRawTransaction>> FetchPageAsync(
        EtherscanOptions settings,
        string action,
        string address,
        long startBlock,
        int page,
        ExplorerMovementKind kind,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(
                BuildUri(settings, action, address, startBlock, page),
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new BlockchainExplorerException(
                    "ExplorerRequestFailed",
                    $"Etherscan retornou HTTP {(int)response.StatusCode}.");
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var parsed = EtherscanResponseReader.Read(body, kind);
            if (parsed.ErrorMessage is not null)
            {
                throw new BlockchainExplorerException(
                    "ExplorerResponseRejected",
                    Redact(parsed.ErrorMessage, settings.ApiKey));
            }

            return parsed.Transactions;
        }
        catch (BlockchainExplorerException)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            throw new BlockchainExplorerException(
                "ExplorerRequestFailed",
                "Falha ao consultar o Etherscan.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BlockchainExplorerException(
                "ExplorerTimeout",
                "Tempo esgotado ao consultar o Etherscan.");
        }
        catch (System.Text.Json.JsonException)
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                "Resposta do Etherscan não pôde ser lida.");
        }
    }

    private static Uri BuildUri(
        EtherscanOptions settings,
        string action,
        string address,
        long startBlock,
        int page)
    {
        var builder = new UriBuilder(settings.BaseUrl)
        {
            Query = string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"chainid={settings.ChainId}&module=account&action={Uri.EscapeDataString(action)}&address={Uri.EscapeDataString(address)}&startblock={startBlock}&endblock=99999999&page={page}&offset={settings.PageSize}&sort=asc&apikey={Uri.EscapeDataString(settings.ApiKey)}"),
        };
        return builder.Uri;
    }

    private static EtherscanSyncCursor ResolveCursor(string? syncCursor, int pageSize)
    {
        if (string.IsNullOrWhiteSpace(syncCursor))
        {
            return EtherscanSyncCursor.Initial(pageSize);
        }

        if (!EtherscanSyncCursor.TryParse(syncCursor, pageSize, out var cursor))
        {
            throw new BlockchainExplorerException(
                "SyncCursorInvalid",
                "O cursor de sincronização deste endereço não é reconhecido.");
        }

        return cursor;
    }

    private static void EnsureValid(EtherscanOptions settings)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            throw new BlockchainExplorerException(
                "ExplorerApiKeyMissing",
                "Configure Blockchain:Etherscan:ApiKey com a chave de API do Etherscan (User Secrets ou variável de ambiente). A sincronização lê só dados públicos e não usa chave de carteira.");
        }

        if (settings.PageSize is < 1 or > 10000)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "Blockchain:Etherscan:PageSize deve estar entre 1 e 10000.");
        }

        if (settings.MaxPages is < 1 or > 20)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "Blockchain:Etherscan:MaxPages deve estar entre 1 e 20.");
        }

        if (settings.ChainId <= 0)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "Blockchain:Etherscan:ChainId deve ser positivo.");
        }

        if (!Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "Blockchain:Etherscan:BaseUrl deve ser um endereço https.");
        }
    }

    private static string Redact(string message, string apiKey)
    {
        var text = string.IsNullOrEmpty(apiKey)
            ? message
            : message.Replace(apiKey, "[redacted]", StringComparison.Ordinal);
        return text.Length <= 300 ? text : text[..300];
    }

    private sealed record StreamRead(
        IReadOnlyList<ExplorerRawTransaction> Items,
        EtherscanStreamCursor Next,
        bool HasMore);
}
