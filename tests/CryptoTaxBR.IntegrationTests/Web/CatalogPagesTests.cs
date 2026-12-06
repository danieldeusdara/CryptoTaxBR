using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CryptoTaxBR.IntegrationTests.Web;

[Collection("IntegrationWeb")]
public sealed class CatalogPagesTests
{
    private readonly HttpClient _client;

    public CatalogPagesTests(CryptoTaxBRWebApplicationFactory factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = true,
        });
    }

    [Theory]
    [InlineData("/networks", "Redes", "Nova rede")]
    [InlineData("/assets", "Ativos", "Novo ativo")]
    [InlineData("/wallets", "Carteiras", "Nova carteira")]
    [InlineData("/resumo", "Resumo mensal fiscal", "Nacional")]
    [InlineData("/imports", "Importar CSV", "Enviar e pré-visualizar")]
    public async Task Catalog_page_returns_success_and_shows_list_and_create_form(
        string path,
        string heading,
        string createSection)
    {
        using var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains(heading, html);
        Assert.Contains(createSection, html);
    }
}