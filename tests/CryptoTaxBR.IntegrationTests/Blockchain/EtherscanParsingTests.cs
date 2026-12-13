using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Infrastructure.Blockchain;

namespace CryptoTaxBR.IntegrationTests.Blockchain;

public sealed class EtherscanParsingTests
{
    [Fact]
    public void Reader_converts_wei_fee_and_token_fields()
    {
        const string json =
            """
            {
              "status": "1",
              "message": "OK",
              "result": [
                {
                  "hash": "0xAbC",
                  "blockNumber": "5",
                  "timeStamp": "1700000000",
                  "from": "0xAAAA",
                  "to": "0xBBBB",
                  "contractAddress": "0xCCCC",
                  "value": "15",
                  "tokenName": "USD Coin",
                  "tokenSymbol": "USDC",
                  "tokenDecimal": "6",
                  "logIndex": "3"
                }
              ]
            }
            """;

        var page = EtherscanResponseReader.Read(json, ExplorerMovementKind.Token);
        var transfer = Assert.Single(page.Transactions);
        Assert.Null(page.ErrorMessage);
        Assert.Equal("0xabc", transfer.Hash);
        Assert.Equal("0xcccc", transfer.TokenContract);
        Assert.Equal(6, transfer.ValueDecimals);
        Assert.Equal(3, transfer.EventIndex);
        Assert.Equal("USDC", transfer.AssetSymbol);
        Assert.True(transfer.Succeeded);
    }

    [Fact]
    public void Reader_treats_an_empty_explorer_result_as_no_rows()
    {
        var page = EtherscanResponseReader.Read(
            """{"status":"0","message":"No transactions found","result":"No transactions found"}""",
            ExplorerMovementKind.Native);

        Assert.Null(page.ErrorMessage);
        Assert.Empty(page.Transactions);
    }

    [Fact]
    public void Reader_returns_the_explorer_error_without_inventing_rows()
    {
        var page = EtherscanResponseReader.Read(
            """{"status":"0","message":"NOTOK","result":"Max rate limit reached"}""",
            ExplorerMovementKind.Native);

        Assert.Equal("Max rate limit reached", page.ErrorMessage);
        Assert.Empty(page.Transactions);
    }

    [Fact]
    public void Cursor_roundtrips_and_a_short_page_advances_the_block()
    {
        var initial = EtherscanSyncCursor.Initial(100);
        Assert.True(EtherscanSyncCursor.TryParse(initial.Format(), 100, out var parsed));
        Assert.Equal(initial, parsed);

        var advanced = EtherscanSyncCursor.Advance(initial.Native, [40, 41], pagesFetched: 1, reachedEnd: true);
        Assert.Equal(new EtherscanStreamCursor(42, 1, 41), advanced);

        var truncated = EtherscanSyncCursor.Advance(initial.Native, [40], pagesFetched: 2, reachedEnd: false);
        Assert.Equal(new EtherscanStreamCursor(0, 3, 40), truncated);
    }

    [Fact]
    public void Cursor_page_size_change_restarts_at_the_highest_seen_block()
    {
        var stored = new EtherscanSyncCursor(
            new EtherscanStreamCursor(0, 4, 80),
            new EtherscanStreamCursor(90, 1, 89),
            PageSize: 100);

        Assert.True(EtherscanSyncCursor.TryParse(stored.Format(), configuredPageSize: 50, out var cursor));
        Assert.Equal(new EtherscanStreamCursor(80, 1, 80), cursor.Native);
        Assert.Equal(50, cursor.PageSize);
    }

    [Fact]
    public void Unknown_cursor_text_is_rejected()
    {
        Assert.False(EtherscanSyncCursor.TryParse("0", 100, out _));
    }
}
