using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace CryptoTaxBR.IntegrationTests.Web;

public sealed class CryptoTaxBRWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = BuildDefaultConnectionString(),
            });
        });

        builder.ConfigureServices(services =>
        {
            foreach (var descriptor in services.Where(d => d.ServiceType == typeof(IJSRuntime)).ToList())
            {
                services.Remove(descriptor);
            }

            services.AddSingleton<IJSRuntime, StubJsRuntime>();
        });

        builder.UseEnvironment("Development");
    }

    private static string BuildDefaultConnectionString()
    {
        var password = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD");
        if (string.IsNullOrWhiteSpace(password))
        {
            password = "integration-test";
        }

        return $"Host=localhost;Port=5432;Database=cryptotaxbr;Username=cryptotaxbr;Password={password}";
    }
}