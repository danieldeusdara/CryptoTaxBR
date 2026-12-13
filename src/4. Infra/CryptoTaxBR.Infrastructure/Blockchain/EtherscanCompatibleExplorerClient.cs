using CryptoTaxBR.Application.Abstractions.Blockchain;
using Microsoft.Extensions.Options;

namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// Public Etherscan-compatible explorer read (Ethereum, Polygon, Arbitrum mainnet).
/// The API key is an explorer credential, never a wallet key.
/// </summary>
public abstract class EtherscanCompatibleExplorerClient(
    HttpClient httpClient,
    IOptions<EtherscanChainOptionsBase> options)
    : IBlockchainExplorerClient
{
    private readonly EtherscanChainOptionsBase _settings = options.Value;
    private readonly EtherscanNativeAsset _native = EtherscanNativeAsset.FromOptions(options.Value);

    public string NetworkKey => _settings.NetworkKey;

    public long ChainId => _settings.ChainId;

    public async Task<ExplorerAddressRead> ReadAddressAsync(
        string address,
        string? syncCursor,
        CancellationToken cancellationToken)
    {
        var settings = _settings;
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
        EtherscanChainOptionsBase settings,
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
        EtherscanChainOptionsBase settings,
        string action,
        string address,
        long startBlock,
        int page,
        ExplorerMovementKind kind,
        CancellationToken cancellationToken)
    {
        var label = settings.ExplorerName;
        try
        {
            using var response = await httpClient.GetAsync(
                BuildUri(settings, action, address, startBlock, page),
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new BlockchainExplorerException(
                    "ExplorerRequestFailed",
                    $"{label} retornou HTTP {(int)response.StatusCode}.");
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var parsed = EtherscanResponseReader.Read(body, kind, _native);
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
                $"Falha ao consultar o {label}.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BlockchainExplorerException(
                "ExplorerTimeout",
                $"Tempo esgotado ao consultar o {label}.");
        }
        catch (System.Text.Json.JsonException)
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                $"Resposta do {label} não pôde ser lida.");
        }
    }

    private static Uri BuildUri(
        EtherscanChainOptionsBase settings,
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

    private static void EnsureValid(EtherscanChainOptionsBase settings)
    {
        if (string.IsNullOrWhiteSpace(settings.NetworkKey))
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "A rede do explorer Etherscan-compatible não está configurada.");
        }

        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            throw new BlockchainExplorerException(
                "ExplorerApiKeyMissing",
                $"Configure a chave de API do {settings.ExplorerName} (mesma chave do Etherscan na API v2, User Secrets ou variável de ambiente). A sincronização lê só dados públicos e não usa chave de carteira.");
        }

        if (settings.PageSize is < 1 or > 10000)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "PageSize do explorer deve estar entre 1 e 10000.");
        }

        if (settings.MaxPages is < 1 or > 20)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "MaxPages do explorer deve estar entre 1 e 20.");
        }

        if (settings.ChainId <= 0)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "ChainId do explorer deve ser positivo.");
        }

        if (string.IsNullOrWhiteSpace(settings.NativeAssetIdentifier)
            || string.IsNullOrWhiteSpace(settings.NativeSymbol)
            || string.IsNullOrWhiteSpace(settings.NativeName))
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "Identificador, símbolo e nome do ativo nativo devem estar configurados.");
        }

        if (!Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "BaseUrl do explorer deve ser um endereço https.");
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