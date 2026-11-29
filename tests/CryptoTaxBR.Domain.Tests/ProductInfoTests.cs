using CryptoTaxBR.Domain;

namespace CryptoTaxBR.Domain.Tests;

public sealed class ProductInfoTests
{
    [Fact]
    public void ApplicationName_is_defined()
    {
        Assert.Equal("CryptoTax BR", ProductInfo.ApplicationName);
    }
}