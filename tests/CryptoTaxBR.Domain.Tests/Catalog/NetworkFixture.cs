using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Domain.Tests.Catalog;

internal static class NetworkFixture
{
    public static Network Ethereum() =>
        Network.Create(
            Guid.NewGuid(),
            "Ethereum",
            NetworkKey.Create("ethereum-mainnet"),
            NetworkFamily.Evm,
            1,
            "https://etherscan.io");

    public static Network Solana() =>
        Network.Create(
            Guid.NewGuid(),
            "Solana",
            NetworkKey.Create("solana-mainnet"),
            NetworkFamily.Solana,
            null,
            null);

    public static Network Other() =>
        Network.Create(
            Guid.NewGuid(),
            "Other",
            NetworkKey.Create("other-mainnet"),
            NetworkFamily.Other,
            null,
            null);
}
