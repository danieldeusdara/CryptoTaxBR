using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CryptoTaxBR.IntegrationTests.Web;

public sealed class HomePageTests : IClassFixture<CryptoTaxBRWebApplicationFactory>
{
    private readonly HttpClient _client;

    public HomePageTests(CryptoTaxBRWebApplicationFactory factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = true,
        });
    }

    [Fact]
    public async Task Home_page_returns_success_and_identifies_the_application()
    {
        using var response = await _client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("CryptoTax BR", html);
    }
}