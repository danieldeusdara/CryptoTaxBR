using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Domain.Tests.Catalog;

public sealed class WalletInvariantTests
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 11, 29, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Evm_address_is_unique_per_network_inside_the_wallet_after_normalization()
    {
        var wallet = CreateWallet();
        var ethereum = NetworkFixture.Ethereum();
        wallet.AddAddress(Guid.NewGuid(), ethereum, "0xAbC", "main", isOwnedByUser: true);

        var exception = Assert.Throws<DomainException>(() =>
            wallet.AddAddress(Guid.NewGuid(), ethereum, "0xabc", "copy", isOwnedByUser: true));

        Assert.Equal("AddressAlreadyRegistered", exception.Code);
        Assert.Equal("0xabc", Assert.Single(wallet.Addresses).Address.Value);
    }

    [Fact]
    public void Same_address_text_is_allowed_on_different_networks()
    {
        var wallet = CreateWallet();
        wallet.AddAddress(Guid.NewGuid(), NetworkFixture.Ethereum(), "0xabc", null, true);
        wallet.AddAddress(Guid.NewGuid(), NetworkFixture.Other(), "0xabc", null, true);

        Assert.Equal(2, wallet.Addresses.Count);
    }

    [Fact]
    public void Solana_address_preserves_case()
    {
        const string address = "So11111111111111111111111111111111111111112";
        var wallet = CreateWallet();

        var stored = wallet.AddAddress(Guid.NewGuid(), NetworkFixture.Solana(), $" {address} ", "hot", true);

        Assert.Equal(address, stored.Address.Value);
        Assert.Equal("hot", stored.AddressLabel);
    }

    [Fact]
    public void Blank_address_is_rejected()
    {
        var wallet = CreateWallet();

        var exception = Assert.Throws<DomainException>(() =>
            wallet.AddAddress(Guid.NewGuid(), NetworkFixture.Ethereum(), "  ", null, true));

        Assert.Equal("AddressRequired", exception.Code);
    }

    [Fact]
    public void Sync_timestamp_cannot_move_backwards()
    {
        var wallet = CreateWallet();
        var address = wallet.AddAddress(Guid.NewGuid(), NetworkFixture.Ethereum(), "0xabc", null, true);
        address.RecordSync(CreatedAt, "cursor-1");

        var exception = Assert.Throws<DomainException>(() => address.RecordSync(CreatedAt.AddMinutes(-1), "cursor-0"));

        Assert.Equal("SyncOutOfOrder", exception.Code);
        Assert.Equal(CreatedAt, address.FirstSeenAt);
        Assert.Equal("cursor-1", address.SyncCursor);
    }

    [Fact]
    public void Ownership_is_explicit()
    {
        var wallet = Wallet.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Watch",
            WalletType.Software,
            providerLabel: null,
            isOwnedByUser: false,
            CreatedAt);

        Assert.False(wallet.IsOwnedByUser);
        Assert.Equal(WalletType.Software, wallet.WalletType);
    }

    private static Wallet CreateWallet() =>
        Wallet.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Ledger",
            WalletType.Hardware,
            "Ledger",
            isOwnedByUser: true,
            CreatedAt);
}
