using System.Reflection;
using CryptoTaxBR.Domain;

namespace CryptoTaxBR.Domain.Tests;

public sealed class AssemblyBoundaryTests
{
    [Fact]
    public void Domain_does_not_reference_infrastructure_frameworks()
    {
        var forbiddenPrefixes = new[]
        {
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore",
            "Npgsql",
        };

        var references = typeof(ProductInfo).Assembly
            .GetReferencedAssemblies()
            .Select(r => r.Name ?? string.Empty);

        foreach (var prefix in forbiddenPrefixes)
        {
            Assert.DoesNotContain(references, name => name.StartsWith(prefix, StringComparison.Ordinal));
        }
    }
}