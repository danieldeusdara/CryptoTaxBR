namespace CryptoTaxBR.IntegrationTests.Web;

[CollectionDefinition("IntegrationWeb", DisableParallelization = true)]
public sealed class IntegrationWebCollection : ICollectionFixture<CryptoTaxBRWebApplicationFactory>;