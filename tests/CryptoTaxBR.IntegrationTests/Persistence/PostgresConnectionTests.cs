using CryptoTaxBR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.IntegrationTests.Persistence;

public sealed class PostgresConnectionTests
{
    /// <summary>
    /// Executado apenas quando a variável CRYPTOTAXBR_INTEGRATION_CONNECTION estiver definida
    /// (por exemplo, com o PostgreSQL do Docker Compose em execução).
    /// </summary>
    [Fact]
    public async Task Can_open_connection_when_integration_connection_is_configured()
    {
        var connectionString = Environment.GetEnvironmentVariable("CRYPTOTAXBR_INTEGRATION_CONNECTION");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var context = new AppDbContext(options);
        var canConnect = await context.Database.CanConnectAsync();

        Assert.True(canConnect);
    }
}