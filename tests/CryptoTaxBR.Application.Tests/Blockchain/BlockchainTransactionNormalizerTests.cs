using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Application.Features.Blockchain;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Tests.Blockchain;

public sealed class BlockchainTransactionNormalizerTests
{
    private const string Watched = "0x1111111111111111111111111111111111111111";
    private const string Other = "0x2222222222222222222222222222222222222222";
    private const string Hash = "0xabc123";

    private readonly BlockchainTransactionNormalizer _normalizer = new();

    [Fact]
    public void Incoming_ether_becomes_one_eth_deposit()
    {
        var result = _normalizer.Normalize(Native(from: Other, to: Watched, value: "1000000000000000000"), Watched, "ethereum-mainnet");

        var draft = Assert.Single(result.Drafts);
        Assert.Equal(TransactionType.Deposit, draft.TransactionType);
        Assert.Equal(TransactionStatus.Normalized, draft.Status);
        Assert.NotNull(draft.Leg);
        Assert.Equal(LegDirection.In, draft.Leg!.Direction);
        Assert.Equal(1m, draft.Leg.Quantity);
        Assert.Equal("eth", draft.Leg.NativeAssetIdentifier);
    }

    [Fact]
    public void One_wei_stays_a_positive_quantity()
    {
        var result = _normalizer.Normalize(Native(from: Other, to: Watched, value: "1"), Watched, "ethereum-mainnet");

        var draft = Assert.Single(result.Drafts);
        Assert.Equal(0.000000000000000001m, draft.Leg!.Quantity);
    }

    [Fact]
    public void Outgoing_ether_separates_value_and_network_fee()
    {
        var result = _normalizer.Normalize(
            Native(from: Watched, to: Other, value: "1000000000000000000", fee: "420000000000000"),
            Watched,
            "ethereum-mainnet");

        Assert.Equal(2, result.Drafts.Count);
        var withdrawal = Assert.Single(result.Drafts, draft => draft.TransactionType == TransactionType.Withdrawal);
        var fee = Assert.Single(result.Drafts, draft => draft.TransactionType == TransactionType.Fee);
        Assert.Equal(1m, withdrawal.Leg!.Quantity);
        Assert.Equal(LegDirection.Out, withdrawal.Leg.Direction);
        Assert.Equal(0.00042m, fee.Leg!.Quantity);
        Assert.Equal(LegDirection.Out, fee.Leg.Direction);
        Assert.NotEqual(withdrawal.ExternalId, fee.ExternalId);
    }

    [Fact]
    public void Known_zero_value_does_not_create_a_leg()
    {
        var result = _normalizer.Normalize(
            Native(from: Watched, to: Other, value: "0", fee: "0"),
            Watched,
            "ethereum-mainnet");

        Assert.Empty(result.Drafts);
    }

    [Fact]
    public void Missing_token_decimals_stay_pending_review()
    {
        var raw = Token(value: "1000", decimals: null);
        var result = _normalizer.Normalize(raw, Watched, "ethereum-mainnet");

        var draft = Assert.Single(result.Drafts);
        Assert.Equal(TransactionStatus.NeedsReview, draft.Status);
        Assert.Null(draft.Leg);
        Assert.DoesNotContain(result.Drafts, item => item.Leg is { Quantity: 0m });
    }

    [Fact]
    public void Amount_outside_decimal_precision_is_not_imported_as_zero()
    {
        var raw = Native(from: Other, to: Watched, value: new string('9', 40));
        var result = _normalizer.Normalize(raw, Watched, "ethereum-mainnet");

        var draft = Assert.Single(result.Drafts);
        Assert.Equal(TransactionStatus.NeedsReview, draft.Status);
        Assert.Null(draft.Leg);
    }

    [Fact]
    public void Reverted_transfer_keeps_the_fee_and_drops_the_value()
    {
        var result = _normalizer.Normalize(
            Native(from: Watched, to: Other, value: "1000000000000000000", fee: "420000000000000", succeeded: false),
            Watched,
            "ethereum-mainnet");

        var draft = Assert.Single(result.Drafts);
        Assert.Equal(TransactionType.Fee, draft.TransactionType);
        Assert.Equal(0.00042m, draft.Leg!.Quantity);
    }

    [Fact]
    public void Solana_addresses_keep_base58_casing_for_role_detection()
    {
        const string watched = "So11111111111111111111111111111111111111112";
        const string other = "EPjFWdd5AufqSSqeM2qN1xzybapC8G4wEGGkZwyTDt1v";
        var raw = new ExplorerRawTransaction(
            "sigCaseSensitive",
            BlockNumber: 1,
            DateTimeOffset.FromUnixTimeSeconds(1_700_000_000),
            other,
            watched,
            ExplorerMovementKind.Native,
            "sol",
            "SOL",
            "Solana",
            "1000000000",
            9,
            FeeRaw: null,
            FeeDecimals: null,
            TokenContract: null,
            EventIndex: null,
            Succeeded: true,
            RawJson: "{}");

        var result = _normalizer.Normalize(raw, watched, "solana-mainnet");

        var draft = Assert.Single(result.Drafts);
        Assert.Equal(TransactionType.Deposit, draft.TransactionType);
        Assert.Contains("Solana", draft.Description, StringComparison.Ordinal);
    }

    [Fact]
    public void Fingerprint_is_stable_and_depends_on_the_watched_address()
    {
        var raw = Native(from: Other, to: Watched, value: "1000000000000000000");
        var first = _normalizer.Normalize(raw, Watched, "ethereum-mainnet");
        var second = _normalizer.Normalize(raw, Watched, "ethereum-mainnet");
        var otherWallet = _normalizer.Normalize(raw, Other, "ethereum-mainnet");

        Assert.Equal(first.SourceFingerprint, second.SourceFingerprint);
        Assert.Equal(first.Drafts[0].ExternalId, second.Drafts[0].ExternalId);
        Assert.NotEqual(first.SourceFingerprint, otherWallet.SourceFingerprint);
    }

    private static ExplorerRawTransaction Native(
        string from,
        string to,
        string value,
        string? fee = null,
        bool? succeeded = true) =>
        new(
            Hash,
            BlockNumber: 10,
            DateTimeOffset.FromUnixTimeSeconds(1_700_000_000),
            from,
            to,
            ExplorerMovementKind.Native,
            NativeAssetIdentifier: "eth",
            AssetSymbol: "ETH",
            AssetName: "Ether",
            value,
            ValueDecimals: 18,
            fee,
            fee is null ? null : 18,
            TokenContract: null,
            EventIndex: null,
            succeeded,
            RawJson: "{}");

    private static ExplorerRawTransaction Token(string value, int? decimals) =>
        new(
            Hash,
            BlockNumber: 10,
            DateTimeOffset.FromUnixTimeSeconds(1_700_000_000),
            Other,
            Watched,
            ExplorerMovementKind.Token,
            NativeAssetIdentifier: null,
            AssetSymbol: "USDC",
            AssetName: "USD Coin",
            value,
            decimals,
            FeeRaw: null,
            FeeDecimals: null,
            TokenContract: "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48",
            EventIndex: 4,
            Succeeded: true,
            RawJson: "{}");
}
