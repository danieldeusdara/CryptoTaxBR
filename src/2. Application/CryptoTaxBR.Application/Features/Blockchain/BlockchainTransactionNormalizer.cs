using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Blockchain;

/// <summary>
/// Maps one public explorer row into canonical drafts.
/// Idempotency key is a SHA-256 of the normalized row fields (network, hash, kind, contract, log index, value, watched address).
/// The same hash can still yield several drafts (incoming value, outgoing value, network fee) because one chain transaction is not one economic event.
/// A second identical token transfer in the same transaction collides when the explorer omits the log index.
/// </summary>
public sealed class BlockchainTransactionNormalizer
{
    private const int MaxDescriptionLength = 1000;
    private const int MaxSymbolLength = 100;
    private const int MaxNameLength = 200;

    public ChainNormalizationResult Normalize(
        ExplorerRawTransaction raw,
        string watchedAddress,
        string networkKey)
    {
        ArgumentNullException.ThrowIfNull(raw);
        var network = networkKey.Trim().ToLowerInvariant();
        var watched = NormalizeAddress(watchedAddress, network);
        var from = NormalizeAddress(raw.From, network);
        var to = string.IsNullOrWhiteSpace(raw.To) ? null : NormalizeAddress(raw.To, network);
        var hash = BlockchainNetworks.UsesCaseSensitiveAddresses(network)
            ? raw.Hash.Trim()
            : raw.Hash.Trim().ToLowerInvariant();
        var contract = string.IsNullOrWhiteSpace(raw.TokenContract)
            ? null
            : raw.TokenContract.Trim().ToLowerInvariant();

        var sourceFingerprint = Fingerprint(
            network,
            watched,
            raw.Kind,
            hash,
            contract,
            raw.EventIndex,
            raw.ValueRaw,
            from,
            to ?? string.Empty,
            role: "row");

        var drafts = new List<ChainTransactionDraft>();
        var role = ResolveRole(from, to, watched);
        if (role == WalletRole.None)
        {
            return new ChainNormalizationResult(sourceFingerprint, drafts);
        }

        if (raw.Kind == ExplorerMovementKind.Token)
        {
            AddValueDrafts(drafts, raw, network, hash, contract, watched, from, to, role, isNative: false);
            return new ChainNormalizationResult(sourceFingerprint, drafts);
        }

        AddValueDrafts(drafts, raw, network, hash, contract, watched, from, to, role, isNative: true);
        if (role is WalletRole.Outgoing or WalletRole.Self)
        {
            AddFeeDraft(drafts, raw, network, hash, watched, from, to);
        }

        return new ChainNormalizationResult(sourceFingerprint, drafts);
    }

    private static void AddValueDrafts(
        List<ChainTransactionDraft> drafts,
        ExplorerRawTransaction raw,
        string network,
        string hash,
        string? contract,
        string watched,
        string from,
        string? to,
        WalletRole role,
        bool isNative)
    {
        if (raw.Succeeded == false)
        {
            return;
        }

        if (raw.Succeeded is null || !TryReadAmount(raw.ValueRaw, raw.ValueDecimals, out var quantity))
        {
            drafts.Add(ReviewDraft(
                raw,
                network,
                hash,
                contract,
                watched,
                from,
                to,
                "unknown",
                "Quantidade indisponível. O valor não foi lançado e não foi tratado como zero."));
            return;
        }

        if (quantity == 0m)
        {
            return;
        }

        if (role is WalletRole.Incoming or WalletRole.Self)
        {
            drafts.Add(AmountDraft(
                raw,
                network,
                hash,
                contract,
                watched,
                from,
                to,
                "in",
                LegDirection.In,
                TransactionType.Deposit,
                quantity,
                isNative));
        }

        if (role is WalletRole.Outgoing or WalletRole.Self)
        {
            drafts.Add(AmountDraft(
                raw,
                network,
                hash,
                contract,
                watched,
                from,
                to,
                "out",
                LegDirection.Out,
                TransactionType.Withdrawal,
                quantity,
                isNative));
        }
    }

    private static void AddFeeDraft(
        List<ChainTransactionDraft> drafts,
        ExplorerRawTransaction raw,
        string network,
        string hash,
        string watched,
        string from,
        string? to)
    {
        if (!TryReadAmount(raw.FeeRaw, raw.FeeDecimals, out var fee))
        {
            drafts.Add(ReviewDraft(
                raw,
                network,
                hash,
                contract: null,
                watched,
                from,
                to,
                "fee-unknown",
                "Taxa de rede indisponível. A taxa não foi lançada e não foi tratada como zero."));
            return;
        }

        if (fee == 0m)
        {
            return;
        }

        if (!TryNativeIdentity(raw, out var symbol, out var name, out var identifier))
        {
            drafts.Add(ReviewDraft(
                raw,
                network,
                hash,
                contract: null,
                watched,
                from,
                to,
                "fee-unknown",
                "Taxa de rede sem ativo nativo identificado."));
            return;
        }

        var description = Fit($"{NetworkFeeLabel(network)} Hash {hash}. De {from} para {to ?? "—"}.");
        drafts.Add(new ChainTransactionDraft(
            ExternalId(network, hash, ExplorerMovementKind.Native, null, null, raw.FeeRaw, watched, "fee"),
            hash,
            EventIndex: null,
            TransactionType.Fee,
            TransactionStatus.Normalized,
            raw.OccurredAt,
            description,
            new ChainLegDraft(
                identifier,
                TokenContract: null,
                symbol,
                name,
                raw.FeeDecimals,
                LegDirection.Out,
                fee,
                "Taxa de rede")));
    }

    private static ChainTransactionDraft AmountDraft(
        ExplorerRawTransaction raw,
        string network,
        string hash,
        string? contract,
        string watched,
        string from,
        string? to,
        string role,
        LegDirection direction,
        TransactionType transactionType,
        decimal quantity,
        bool isNative)
    {
        if (!TryMovementIdentity(raw, isNative, contract, out var symbol, out var name, out var identifier, out var tokenContract))
        {
            return ReviewDraft(
                raw,
                network,
                hash,
                contract,
                watched,
                from,
                to,
                role + "-identity",
                "Ativo não identificado. A quantidade não foi lançada.");
        }

        var directionLabel = direction == LegDirection.In ? "recebido" : "enviado";
        var assetLabel = symbol;
        var contractLabel = tokenContract is null ? string.Empty : $" Contrato {tokenContract}.";
        var description = Fit($"{assetLabel} {directionLabel} na {NetworkLabel(network)}.{contractLabel} Hash {hash}. De {from} para {to ?? "—"}.");

        return new ChainTransactionDraft(
            ExternalId(network, hash, raw.Kind, tokenContract, raw.EventIndex, raw.ValueRaw, watched, role),
            hash,
            isNative ? null : raw.EventIndex,
            transactionType,
            TransactionStatus.Normalized,
            raw.OccurredAt,
            description,
            new ChainLegDraft(
                isNative ? identifier : null,
                tokenContract,
                symbol,
                name,
                raw.ValueDecimals,
                direction,
                quantity,
                Notes: null));
    }

    private static ChainTransactionDraft ReviewDraft(
        ExplorerRawTransaction raw,
        string network,
        string hash,
        string? contract,
        string watched,
        string from,
        string? to,
        string role,
        string reason)
    {
        var description = Fit($"{reason} Hash {hash}. De {from} para {to ?? "—"}.");
        return new ChainTransactionDraft(
            ExternalId(network, hash, raw.Kind, contract, raw.EventIndex, raw.ValueRaw, watched, role),
            hash,
            raw.EventIndex,
            TransactionType.Unknown,
            TransactionStatus.NeedsReview,
            raw.OccurredAt,
            description,
            Leg: null);
    }

    private static bool TryReadAmount(string? raw, int? decimals, out decimal quantity) =>
        BaseUnitQuantity.TryConvert(raw, decimals, out quantity);

    private static bool TryMovementIdentity(
        ExplorerRawTransaction raw,
        bool isNative,
        string? contract,
        out string symbol,
        out string name,
        out string? identifier,
        out string? tokenContract)
    {
        symbol = string.Empty;
        name = string.Empty;
        identifier = null;
        tokenContract = null;

        if (isNative)
        {
            return TryNativeIdentity(raw, out symbol, out name, out identifier);
        }

        if (string.IsNullOrWhiteSpace(contract) || contract.Contains(':', StringComparison.Ordinal))
        {
            return false;
        }

        if (!TryLabel(raw.AssetSymbol, MaxSymbolLength, out symbol))
        {
            return false;
        }

        if (!TryLabel(raw.AssetName, MaxNameLength, out name))
        {
            name = symbol;
        }

        tokenContract = contract;
        return true;
    }

    private static bool TryNativeIdentity(
        ExplorerRawTransaction raw,
        out string symbol,
        out string name,
        out string? identifier)
    {
        symbol = string.Empty;
        name = string.Empty;
        identifier = null;
        if (!TryLabel(raw.NativeAssetIdentifier, MaxSymbolLength, out var nativeId)
            || !TryLabel(raw.AssetSymbol, MaxSymbolLength, out symbol)
            || !TryLabel(raw.AssetName, MaxNameLength, out name))
        {
            return false;
        }

        identifier = nativeId.ToLowerInvariant();
        return true;
    }

    private static bool TryLabel(string? value, int maxLength, out string label)
    {
        label = value?.Trim() ?? string.Empty;
        return label.Length > 0 && label.Length <= maxLength && !label.Contains(':', StringComparison.Ordinal);
    }

    private static WalletRole ResolveRole(string from, string? to, string watched)
    {
        var outgoing = from == watched;
        var incoming = to == watched;
        if (outgoing && incoming)
        {
            return WalletRole.Self;
        }

        if (incoming)
        {
            return WalletRole.Incoming;
        }

        if (outgoing)
        {
            return WalletRole.Outgoing;
        }

        return WalletRole.None;
    }

    private static string ExternalId(
        string network,
        string hash,
        ExplorerMovementKind kind,
        string? contract,
        int? eventIndex,
        string? valueRaw,
        string watched,
        string role) =>
        Fingerprint(
            network,
            watched,
            kind,
            hash,
            contract,
            eventIndex,
            valueRaw,
            from: string.Empty,
            to: string.Empty,
            role);

    private static string Fingerprint(
        string network,
        string watched,
        ExplorerMovementKind kind,
        string hash,
        string? contract,
        int? eventIndex,
        string? valueRaw,
        string from,
        string to,
        string role)
    {
        var canonical = string.Join(
            '|',
            network,
            watched,
            kind.ToString().ToLowerInvariant(),
            hash,
            contract ?? string.Empty,
            eventIndex?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            valueRaw?.Trim() ?? string.Empty,
            from,
            to,
            role);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    }

    private static string NormalizeAddress(string address, string networkKey) =>
        BlockchainNetworks.UsesCaseSensitiveAddresses(networkKey)
            ? address.Trim()
            : address.Trim().ToLowerInvariant();

    private static string NetworkLabel(string networkKey) =>
        networkKey switch
        {
            BlockchainNetworks.EthereumMainnet => "Ethereum",
            BlockchainNetworks.PolygonMainnet => "Polygon",
            BlockchainNetworks.ArbitrumMainnet => "Arbitrum",
            BlockchainNetworks.AvalancheMainnet => "Avalanche",
            BlockchainNetworks.SolanaMainnet => "Solana",
            BlockchainNetworks.BitcoinMainnet => "Bitcoin",
            BlockchainNetworks.NearMainnet => "NEAR",
            _ => networkKey,
        };

    private static string NetworkFeeLabel(string networkKey) =>
        networkKey switch
        {
            BlockchainNetworks.EthereumMainnet => "Taxa de rede Ethereum.",
            BlockchainNetworks.PolygonMainnet => "Taxa de rede Polygon.",
            BlockchainNetworks.ArbitrumMainnet => "Taxa de rede Arbitrum.",
            BlockchainNetworks.AvalancheMainnet => "Taxa de rede Avalanche.",
            BlockchainNetworks.SolanaMainnet => "Taxa de rede Solana.",
            BlockchainNetworks.BitcoinMainnet => "Taxa de rede Bitcoin.",
            BlockchainNetworks.NearMainnet => "Taxa de rede NEAR.",
            _ => "Taxa de rede.",
        };

    private static string Fit(string description) =>
        description.Length <= MaxDescriptionLength
            ? description
            : description[..MaxDescriptionLength];

    private enum WalletRole
    {
        None = 0,
        Incoming = 1,
        Outgoing = 2,
        Self = 3,
    }
}
