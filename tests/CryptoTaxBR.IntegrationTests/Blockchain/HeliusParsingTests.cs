using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Infrastructure.Blockchain;

namespace CryptoTaxBR.IntegrationTests.Blockchain;

public sealed class HeliusParsingTests
{
    [Fact]
    public void Reader_expands_native_and_token_transfers_with_fee_row()
    {
        const string json =
            """
            [
              {
                "signature": "5xK2pZsign",
                "slot": 250000001,
                "timestamp": 1700000000,
                "fee": 5000,
                "feePayer": "Wallet1111111111111111111111111111111111",
                "nativeTransfers": [
                  {
                    "fromUserAccount": "Sender1111111111111111111111111111111111",
                    "toUserAccount": "Wallet1111111111111111111111111111111111",
                    "amount": 1500000000
                  }
                ],
                "tokenTransfers": [
                  {
                    "fromUserAccount": "Wallet1111111111111111111111111111111111",
                    "toUserAccount": "Recv1111111111111111111111111111111111111",
                    "tokenAmount": 2500000,
                    "mint": "EPjFWdd5AufqSSqeM2qN1xzybapC8G4wEGGkZwyTDt1v"
                  }
                ],
                "accountData": [
                  {
                    "tokenBalanceChanges": [
                      {
                        "mint": "EPjFWdd5AufqSSqeM2qN1xzybapC8G4wEGGkZwyTDt1v",
                        "rawTokenAmount": { "tokenAmount": "2500000", "decimals": 6 }
                      }
                    ]
                  }
                ]
              }
            ]
            """;

        var page = HeliusResponseReader.Read(json);

        Assert.Null(page.ErrorMessage);
        Assert.Equal(1, page.SourceTransactionCount);
        Assert.Equal("5xK2pZsign", page.LastSignature);
        Assert.Equal(3, page.Transactions.Count);

        var native = Assert.Single(page.Transactions, row => row.Kind == ExplorerMovementKind.Native && row.EventIndex == 0);
        Assert.Equal("1500000000", native.ValueRaw);
        Assert.Equal(9, native.ValueDecimals);
        Assert.Equal("sol", native.NativeAssetIdentifier);

        var token = Assert.Single(page.Transactions, row => row.Kind == ExplorerMovementKind.Token);
        Assert.Equal(6, token.ValueDecimals);
        Assert.Equal("2500000", token.ValueRaw);
        Assert.Equal("EPjFWdd5AufqSSqeM2qN1xzybapC8G4wEGGkZwyTDt1v", token.TokenContract);

        var fee = Assert.Single(page.Transactions, row => row.EventIndex == -1);
        Assert.Equal("5000", fee.FeeRaw);
        Assert.Equal("0", fee.ValueRaw);
    }

    [Fact]
    public void Cursor_roundtrips_with_signature()
    {
        var initial = HeliusSyncCursor.Initial(100);
        Assert.True(HeliusSyncCursor.TryParse(initial.Format(), 100, out var parsed));
        Assert.Equal(initial, parsed);

        var advanced = new HeliusSyncCursor(100, "abc+sig/with?");
        var text = advanced.Format();
        Assert.True(HeliusSyncCursor.TryParse(text, 100, out var roundtrip));
        Assert.Equal(advanced, roundtrip);
    }

    [Fact]
    public void Reader_surfaces_api_errors()
    {
        var page = HeliusResponseReader.Read("""{"error":"Invalid API key"}""");

        Assert.Equal("Invalid API key", page.ErrorMessage);
        Assert.Empty(page.Transactions);
    }
}