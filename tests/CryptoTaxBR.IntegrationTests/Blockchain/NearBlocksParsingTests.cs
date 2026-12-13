using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Application.Features.Blockchain;
using CryptoTaxBR.Infrastructure.Blockchain;

namespace CryptoTaxBR.IntegrationTests.Blockchain;

public sealed class NearBlocksParsingTests
{
    [Fact]
    public void Native_reader_maps_transfer_with_scientific_deposit_and_fee()
    {
        const string json =
            """
            {
              "cursor": "abc",
              "txns": [
                {
                  "actions": [{ "action": "TRANSFER" }],
                  "actions_agg": { "deposit": 1e+24 },
                  "block": { "block_height": 100 },
                  "block_timestamp": "1700000000000000000",
                  "receiver_account_id": "recv.near",
                  "signer_account_id": "sender.near",
                  "transaction_hash": "HashNative",
                  "outcomes": { "status": true },
                  "outcomes_agg": { "transaction_fee": 834989537500000000000 }
                }
              ]
            }
            """;

        var page = NearBlocksResponseReader.ReadNativeTransactions(json);

        Assert.Null(page.ErrorMessage);
        Assert.Equal("abc", page.NextCursor);
        var row = Assert.Single(page.Transactions);
        Assert.Equal(ExplorerMovementKind.Native, row.Kind);
        Assert.Equal("1000000000000000000000000", row.ValueRaw);
        Assert.Equal(24, row.ValueDecimals);
        Assert.Equal("near", row.NativeAssetIdentifier);
        Assert.Equal("sender.near", row.From);
        Assert.Equal("recv.near", row.To);
        Assert.Equal("834989537500000000000", row.FeeRaw);
    }

    [Fact]
    public void Ft_reader_maps_transfer_rows_and_skips_mint()
    {
        const string json =
            """
            {
              "txns": [
                {
                  "cause": "TRANSFER",
                  "affected_account_id": "wallet.near",
                  "involved_account_id": "counterparty.near",
                  "delta_amount": "9900000",
                  "block": { "block_height": 200 },
                  "block_timestamp": "1700000000000000001",
                  "transaction_hash": "HashFt",
                  "event_index": "evt-1",
                  "ft": {
                    "contract": "usdc.near",
                    "symbol": "USDC",
                    "name": "USD Coin",
                    "decimals": 6
                  }
                },
                {
                  "cause": "MINT",
                  "affected_account_id": "wallet.near",
                  "delta_amount": "1",
                  "block": { "block_height": 201 },
                  "block_timestamp": "1700000000000000002",
                  "transaction_hash": "HashMint",
                  "ft": { "contract": "token.near", "symbol": "T", "name": "T", "decimals": 6 }
                }
              ]
            }
            """;

        var page = NearBlocksResponseReader.ReadFtTransactions(json);

        Assert.Null(page.ErrorMessage);
        var row = Assert.Single(page.Transactions);
        Assert.Equal(ExplorerMovementKind.Token, row.Kind);
        Assert.Equal("9900000", row.ValueRaw);
        Assert.Equal("counterparty.near", row.From);
        Assert.Equal("wallet.near", row.To);
        Assert.Equal("usdc.near", row.TokenContract);
    }

    [Fact]
    public void Sync_cursor_roundtrips_near_blocks_cursors()
    {
        var initial = NearSyncCursor.Initial(25);
        Assert.True(NearSyncCursor.TryParse(initial.Format(), 25, out var parsed));
        Assert.Equal(initial, parsed);

        var advanced = new NearSyncCursor(25, "eyJpbmRleCI6MH0=", "cursor+ft");
        Assert.True(NearSyncCursor.TryParse(advanced.Format(), 25, out var roundtrip));
        Assert.Equal(advanced, roundtrip);
    }

    [Fact]
    public void Source_keys_cover_avalanche_and_near()
    {
        Assert.Equal(
            BlockchainSourceKeys.EtherscanAvalancheMainnet,
            BlockchainSourceKeys.ForNetworkKey(BlockchainNetworks.AvalancheMainnet));
        Assert.Equal(
            BlockchainSourceKeys.NearBlocksNearMainnet,
            BlockchainSourceKeys.ForNetworkKey(BlockchainNetworks.NearMainnet));
    }
}