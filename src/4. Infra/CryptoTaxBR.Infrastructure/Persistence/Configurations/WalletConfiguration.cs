using CryptoTaxBR.Domain.Networks;
using CryptoTaxBR.Domain.Owners;
using CryptoTaxBR.Domain.Wallets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CryptoTaxBR.Infrastructure.Persistence.Configurations;

public sealed class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.ToTable("Wallets");
        builder.HasKey(wallet => wallet.Id);

        builder.Property(wallet => wallet.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(wallet => wallet.WalletType)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(wallet => wallet.ProviderLabel)
            .HasMaxLength(200);

        builder.Property(wallet => wallet.TaxCustodyScope)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(wallet => wallet.CreatedAt)
            .IsRequired();

        builder.HasIndex(wallet => wallet.OwnerId);

        builder.HasOne<OwnerProfile>()
            .WithMany()
            .HasForeignKey(wallet => wallet.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(wallet => wallet.Addresses)
            .WithOne()
            .HasForeignKey(address => address.WalletId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(wallet => wallet.Addresses)
            .HasField("_addresses")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class WalletAddressConfiguration : IEntityTypeConfiguration<WalletAddress>
{
    public void Configure(EntityTypeBuilder<WalletAddress> builder)
    {
        builder.ToTable("WalletAddresses");
        builder.HasKey(address => address.Id);

        builder.Property(address => address.Address)
            .HasConversion(address => address.Value, value => PublicAddress.FromPersisted(value))
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(address => address.AddressLabel)
            .HasMaxLength(200);

        builder.Property(address => address.SyncCursor)
            .HasMaxLength(2000);

        builder.HasIndex(address => new { address.NetworkId, address.Address })
            .IsUnique();

        builder.HasOne<Network>()
            .WithMany()
            .HasForeignKey(address => address.NetworkId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
