using System.Net;
using System.Text;
using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Infrastructure.Blockchain;
using Microsoft.Extensions.Options;

namespace CryptoTaxBR.IntegrationTests.Blockchain;

public sealed class EtherscanExplorerClientTests
{
    [Fact]
    public async Task Missing_api_key_does_not_call_the_explorer()
    {
        var called = false;
        var client = CreateClient(
            _ =>
            {
                called = true;
                return new HttpResponseMessage(HttpStatusCode.OK);
            },
            apiKey: "");

        var exception = await Assert.ThrowsAsync<BlockchainExplorerException>(() =>
            client.ReadAddressAsync("0xabc", syncCursor: null, CancellationToken.None));

        Assert.Equal("ExplorerApiKeyMissing", exception.Code);
        Assert.DoesNotContain("seed", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(called);
    }

    [Fact]
    public async Task Rejected_response_does_not_echo_the_api_key()
    {
        const string apiKey = "super-secret-key";
        var client = CreateClient(
            _ => Json($$"""{"status":"0","message":"NOTOK","result":"invalid {{apiKey}}"}"""),
            apiKey);

        var exception = await Assert.ThrowsAsync<BlockchainExplorerException>(() =>
            client.ReadAddressAsync("0xabc", syncCursor: null, CancellationToken.None));

        Assert.Equal("ExplorerResponseRejected", exception.Code);
        Assert.DoesNotContain(apiKey, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Full_page_keeps_the_next_page_in_the_cursor()
    {
        const string apiKey = "test-key";
        var requests = new List<Uri>();
        var client = CreateClient(
            request =>
            {
                requests.Add(request.RequestUri!);
                var query = request.RequestUri!.Query;
                if (query.Contains("action=txlist", StringComparison.Ordinal))
                {
                    return Json(NativePage);
                }

                return Json("""{"status":"0","message":"No transactions found","result":[]}""");
            },
            apiKey,
            pageSize: 1,
            maxPages: 1);

        var read = await client.ReadAddressAsync("0xabc", syncCursor: null, CancellationToken.None);

        Assert.True(read.HasMore);
        Assert.Equal("v1|1|n:0:2:100|t:0:1:-1", read.NextCursor);
        Assert.Single(read.Transactions);
        Assert.Equal("420000000000000", read.Transactions[0].FeeRaw);
        Assert.Contains(requests, uri => uri.Query.Contains("action=txlist", StringComparison.Ordinal) && uri.Query.Contains("page=1", StringComparison.Ordinal));
        Assert.Contains(requests, uri => uri.Query.Contains("action=tokentx", StringComparison.Ordinal));
        Assert.All(requests, uri => Assert.Contains("apikey=test-key", uri.Query, StringComparison.Ordinal));
    }

    private static EtherscanExplorerClient CreateClient(
        Func<HttpRequestMessage, HttpResponseMessage> responder,
        string apiKey,
        int pageSize = 100,
        int maxPages = 1)
    {
        var http = new HttpClient(new StubHandler(responder));
        var options = Options.Create(new EtherscanOptions
        {
            ApiKey = apiKey,
            BaseUrl = "https://api.etherscan.io/v2/api",
            ChainId = 1,
            PageSize = pageSize,
            MaxPages = maxPages,
        });
        return new EtherscanExplorerClient(http, options);
    }

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };

    private const string NativePage =
        """
        {
          "status": "1",
          "message": "OK",
          "result": [
            {
              "hash": "0xabc",
              "blockNumber": "100",
              "timeStamp": "1700000000",
              "from": "0x2222222222222222222222222222222222222222",
              "to": "0x1111111111111111111111111111111111111111",
              "value": "1000000000000000000",
              "gasUsed": "21000",
              "gasPrice": "20000000000",
              "isError": "0"
            }
          ]
        }
        """;

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}
