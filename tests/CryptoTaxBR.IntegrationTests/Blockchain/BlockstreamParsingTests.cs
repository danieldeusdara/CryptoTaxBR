using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Infrastructure.Blockchain;

namespace CryptoTaxBR.IntegrationTests.Blockchain;

public sealed class BlockstreamParsingTests
{
    private const string Watched = "bc1qwatchaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    [Fact]
    public void Reader_expands_incoming_outgoing_and_fee_rows()
    {
        const string json =
            """
            [
              {
                "txid": "abc111txid",
                "version": 2,
                "fee": 1000,
                "vin": [
                  {
                    "txid": "prev1",
                    "vout": 0,
                    "prevout": {
                      "scriptpubkey_address": "bc1qsenderbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                      "value": 100000
                    }
                  },
                  {
                    "txid": "prev2",
                    "vout": 1,
                    "prevout": {
                      "scriptpubkey_address": "bc1qwatchaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                      "value": 50000
                    }
                  }
                ],
                "vout": [
                  {
                    "scriptpubkey_address": "bc1qwatchaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                    "value": 120000
                  },
                  {
                    "scriptpubkey_address": "bc1qchangecccccccccccccccccccccccccccccccccccc",
                    "value": 29000
                  }
                ],
                "status": {
                  "confirmed": true,
                  "block_height": 800001,
                  "block_time": 1700000001
                }
              }
            ]
            """;

        var page = BlockstreamResponseReader.Read(json, Watched);

        Assert.Null(page.ErrorMessage);
        Assert.Equal(1, page.SourceTransactionCount);

        var outgoing = Assert.Single(
            page.Transactions,
            row => row.EventIndex == 0 && row.ValueRaw == "50000");
        Assert.Equal(Watched, outgoing.From);

        var incoming = Assert.Single(
            page.Transactions,
            row => row.EventIndex == 1 && row.ValueRaw == "120000");
        Assert.Equal(8, incoming.ValueDecimals);
        Assert.Equal("btc", incoming.NativeAssetIdentifier);
        Assert.Equal(ExplorerMovementKind.Native, incoming.Kind);
        var fee = Assert.Single(page.Transactions, row => row.EventIndex == -1);
        Assert.Equal("1000", fee.FeeRaw);
        Assert.Equal("0", fee.ValueRaw);
    }

    [Fact]
    public void Cursor_roundtrips_backfill_and_tail_phases()
    {
        var initial = BlockstreamSyncCursor.Initial(25);
        Assert.True(BlockstreamSyncCursor.TryParse(initial.Format(), 25, out var parsed));
        Assert.Equal(BlockstreamSyncPhase.Backfill, parsed.Phase);
        Assert.Null(parsed.Txid);

        var tail = new BlockstreamSyncCursor(25, BlockstreamSyncPhase.Tail, "deadbeef");
        Assert.True(BlockstreamSyncCursor.TryParse(tail.Format(), 25, out var roundtrip));
        Assert.Equal(BlockstreamSyncPhase.Tail, roundtrip.Phase);
        Assert.Equal("deadbeef", roundtrip.Txid);
    }
}