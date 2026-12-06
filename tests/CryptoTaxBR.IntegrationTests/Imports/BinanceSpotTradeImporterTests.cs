using System.Text;
using CryptoTaxBR.Application.Abstractions.Imports;
using CryptoTaxBR.Infrastructure.Importers;

namespace CryptoTaxBR.IntegrationTests.Imports;

public sealed class BinanceSpotTradeImporterTests
{
    [Fact]
    public void Parse_recognizes_binance_transaction_history_portuguese_header()
    {
        const string csv = """
            ID do Usuário,Tempo,Conta,Operação,Moeda,Alterar,Observação
            140683677,2026-10-04 20:28:52,Spot,Transaction Spend,BRL,-1500.059,
            140683677,2026-10-04 20:28:52,Spot,Transaction Buy,AVAX,25.73,
            140683677,2026-10-04 20:28:52,Spot,Transaction Fee,AVAX,-0.02573,
            """;

        var importer = new BinanceSpotTradeImporter();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var result = importer.Parse(stream, CancellationToken.None);

        Assert.Empty(result.FileLevelErrors);
        Assert.Equal(ImportCsvLayouts.TransactionHistory, result.Layout);
        Assert.Equal(3, result.Rows.Count);

        var spend = result.Rows[0];
        Assert.Equal("Transaction Spend", spend.Operation);
        Assert.Equal("BRL", spend.Coin);
        Assert.Equal(-1500.059m, spend.Change);
        Assert.Equal("Spot", spend.Account);
        Assert.Empty(spend.Errors);
        Assert.Equal(result.Rows[0].PreviewGroupKey, result.Rows[1].PreviewGroupKey);

        var fee = result.Rows[2];
        Assert.Equal("Transaction Fee", fee.Operation);
        Assert.Equal(-0.02573m, fee.Change);
    }

    [Fact]
    public void Parse_reports_actual_header_when_unrecognized()
    {
        const string csv = """
            ColA,ColB,ColC
            1,2,3
            """;

        var importer = new BinanceSpotTradeImporter();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var result = importer.Parse(stream, CancellationToken.None);

        Assert.Single(result.FileLevelErrors);
        Assert.Contains("ColA, ColB, ColC", result.FileLevelErrors[0]);
        Assert.Contains("Cabeçalho encontrado", result.FileLevelErrors[0]);
    }

    [Fact]
    public void Parse_recognizes_binance_trade_history_with_asset_suffixes()
    {
        const string csv = """
            Date(UTC),Pair,Side,Price,Executed,Amount,Fee
            2024-06-01 10:15:30,BTCUSDT,BUY,65000.10,0.001BTC,65.0001USDT,0.00001BNB
            2024-06-01 11:00:00,ETHUSDT,SELL,3500,0.5ETH,1750USDT,0.175USDT
            """;

        var importer = new BinanceSpotTradeImporter();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var result = importer.Parse(stream, CancellationToken.None);

        Assert.Empty(result.FileLevelErrors);
        Assert.Equal(2, result.Rows.Count);

        var first = result.Rows[0];
        Assert.Equal("BTCUSDT", first.Pair);
        Assert.Equal("BUY", first.Side);
        Assert.Equal(0.001m, first.ExecutedQuantity);
        Assert.Equal("BTC", first.ExecutedAsset);
        Assert.Equal(65.0001m, first.QuoteAmount);
        Assert.Equal("USDT", first.QuoteAsset);
        Assert.Equal(0.00001m, first.FeeQuantity);
        Assert.Equal("BNB", first.FeeAsset);
        Assert.Empty(first.Errors);
        Assert.NotNull(first.OccurredAtUtc);
        Assert.Equal(DateTimeKind.Utc, first.OccurredAtUtc!.Value.UtcDateTime.Kind);
    }
}