namespace CryptoTaxBR.Application.Abstractions.Imports;

public interface IExchangeCsvImporterResolver
{
    IExchangeCsvImporter Resolve(string sourceKey);
}