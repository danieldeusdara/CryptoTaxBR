using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace CryptoTaxBR.Infrastructure.Persistence;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    private const string FallbackConnectionString =
        "Host=localhost;Port=5432;Database=cryptotaxbr;Username=cryptotaxbr;Password=changeme";

    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(ResolveConnectionString());

        return new AppDbContext(optionsBuilder.Options);
    }

    private static string ResolveConnectionString()
    {
        var fromEnv = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        if (!string.IsNullOrWhiteSpace(fromEnv))
        {
            return fromEnv;
        }

        foreach (var settingsPath in GetWebDevelopmentSettingsCandidates())
        {
            if (!File.Exists(settingsPath))
            {
                continue;
            }

            var configuration = new ConfigurationBuilder()
                .AddJsonFile(settingsPath, optional: false)
                .Build();

            var fromSettings = configuration.GetConnectionString("DefaultConnection");
            if (!string.IsNullOrWhiteSpace(fromSettings))
            {
                return fromSettings;
            }
        }

        return FallbackConnectionString;
    }

    private static IEnumerable<string> GetWebDevelopmentSettingsCandidates()
    {
        yield return Path.GetFullPath(Path.Combine(
            Directory.GetCurrentDirectory(),
            "src",
            "1. Presentation",
            "CryptoTaxBR.Web",
            "appsettings.Development.json"));

        var infrastructureProjectDir = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));

        yield return Path.GetFullPath(Path.Combine(
            infrastructureProjectDir,
            "..",
            "..",
            "1. Presentation",
            "CryptoTaxBR.Web",
            "appsettings.Development.json"));
    }
}