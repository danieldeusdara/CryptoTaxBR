using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Application.Features.Blockchain;
using Microsoft.Extensions.Options;

namespace CryptoTaxBR.Infrastructure.Blockchain;

/// <summary>
/// Read-only Helius Enhanced Transactions for Solana mainnet (native + SPL transfers). API key is explorer-only.
/// </summary>
public sealed class HeliusExplorerClient(HttpClient httpClient, IOptions<HeliusOptions> options)
    : IBlockchainExplorerClient
{
    public string NetworkKey => BlockchainNetworks.SolanaMainnet;

    public long ChainId => options.Value.ChainId;

    public async Task<ExplorerAddressRead> ReadAddressAsync(
        string address,
        string? syncCursor,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        EnsureValid(settings);
        var cursor = ResolveCursor(syncCursor, settings.PageSize);

        var items = new List<ExplorerRawTransaction>();
        var after = cursor.AfterSignature;
        var pagesFetched = 0;
        string? lastSignature = after;
        while (pagesFetched < settings.MaxPages)
        {
            var page = await FetchPageAsync(settings, address, after, cancellationToken);
            items.AddRange(page.Transactions);
            pagesFetched++;
            if (page.LastSignature is not null)
            {
                lastSignature = page.LastSignature;
            }

            if (page.SourceTransactionCount == 0)
            {
                break;
            }

            if (page.LastSignature is null || page.SourceTransactionCount < settings.PageSize)
            {
                var done = new HeliusSyncCursor(settings.PageSize, lastSignature);
                return new ExplorerAddressRead(items, HasMore: false, done.Format());
            }

            after = page.LastSignature;
        }

        var truncated = new HeliusSyncCursor(settings.PageSize, lastSignature);
        return new ExplorerAddressRead(items, HasMore: true, truncated.Format());
    }

    private async Task<HeliusPage> FetchPageAsync(
        HeliusOptions settings,
        string address,
        string? afterSignature,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(
                BuildUri(settings, address, afterSignature),
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new BlockchainExplorerException(
                    "ExplorerRequestFailed",
                    $"Helius retornou HTTP {(int)response.StatusCode}.");
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var parsed = HeliusResponseReader.Read(body);
            if (parsed.ErrorMessage is not null)
            {
                throw new BlockchainExplorerException(
                    "ExplorerResponseRejected",
                    Redact(parsed.ErrorMessage, settings.ApiKey));
            }

            return parsed;
        }
        catch (BlockchainExplorerException)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            throw new BlockchainExplorerException(
                "ExplorerRequestFailed",
                "Falha ao consultar o Helius.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BlockchainExplorerException(
                "ExplorerTimeout",
                "Tempo esgotado ao consultar o Helius.");
        }
        catch (System.Text.Json.JsonException)
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                "Resposta do Helius não pôde ser lida.");
        }
    }

    private static Uri BuildUri(HeliusOptions settings, string address, string? afterSignature)
    {
        var basePath = settings.BaseUrl.TrimEnd('/');
        var query = string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"api-key={Uri.EscapeDataString(settings.ApiKey)}&limit={settings.PageSize}&sort-order=asc&commitment=finalized");
        if (!string.IsNullOrWhiteSpace(afterSignature))
        {
            query += "&after-signature=" + Uri.EscapeDataString(afterSignature);
        }

        return new Uri($"{basePath}/v0/addresses/{Uri.EscapeDataString(address)}/transactions?{query}");
    }

    private static HeliusSyncCursor ResolveCursor(string? syncCursor, int pageSize)
    {
        if (string.IsNullOrWhiteSpace(syncCursor))
        {
            return HeliusSyncCursor.Initial(pageSize);
        }

        if (!HeliusSyncCursor.TryParse(syncCursor, pageSize, out var cursor))
        {
            throw new BlockchainExplorerException(
                "SyncCursorInvalid",
                "O cursor de sincronização deste endereço não é reconhecido.");
        }

        return cursor;
    }

    private static void EnsureValid(HeliusOptions settings)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            throw new BlockchainExplorerException(
                "ExplorerApiKeyMissing",
                "Configure Blockchain:Helius:ApiKey com a chave de API do Helius (https://dashboard.helius.dev — User Secrets ou variável de ambiente). A sincronização lê só dados públicos e não usa chave de carteira.");
        }

        if (settings.PageSize is < 1 or > 100)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "Blockchain:Helius:PageSize deve estar entre 1 e 100.");
        }

        if (settings.MaxPages is < 1 or > 20)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "Blockchain:Helius:MaxPages deve estar entre 1 e 20.");
        }

        if (!Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new BlockchainExplorerException(
                "ExplorerConfigurationInvalid",
                "Blockchain:Helius:BaseUrl deve ser um endereço https.");
        }
    }

    private static string Redact(string message, string apiKey)
    {
        var text = string.IsNullOrEmpty(apiKey)
            ? message
            : message.Replace(apiKey, "[redacted]", StringComparison.Ordinal);
        return text.Length <= 300 ? text : text[..300];
    }
}