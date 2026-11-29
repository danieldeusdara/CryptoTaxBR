using CryptoTaxBR.Application.DependencyInjection;
using CryptoTaxBR.Domain;

namespace CryptoTaxBR.Application.Tests;

public sealed class AssemblyBoundaryTests
{
    [Fact]
    public void Application_depends_on_Domain_not_infrastructure()
    {
        Assert.Equal("CryptoTax BR", ProductInfo.ApplicationName);

        var forbiddenPrefixes = new[]
        {
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore",
            "Npgsql",
        };

        var references = typeof(ApplicationServiceCollectionExtensions).Assembly
            .GetReferencedAssemblies()
            .Select(r => r.Name ?? string.Empty);

        foreach (var prefix in forbiddenPrefixes)
        {
            Assert.DoesNotContain(references, name => name.StartsWith(prefix, StringComparison.Ordinal));
        }
    }
}