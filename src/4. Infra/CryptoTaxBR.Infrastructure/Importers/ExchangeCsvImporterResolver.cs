using CryptoTaxBR.Application.Abstractions.Imports;

namespace CryptoTaxBR.Infrastructure.Importers;

public sealed class ExchangeCsvImporterResolver(IEnumerable<IExchangeCsvImporter> importers)
    : IExchangeCsvImporterResolver
{
    public IExchangeCsvImporter Resolve(string sourceKey)
    {
        var importer = importers.FirstOrDefault(
            candidate => string.Equals(candidate.SourceKey, sourceKey, StringComparison.OrdinalIgnoreCase));

        if (importer is null)
        {
            throw new KeyNotFoundException($"No CSV importer registered for source key '{sourceKey}'.");
        }

        return importer;
    }
}