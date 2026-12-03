using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Networks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CryptoTaxBR.Infrastructure.Persistence.Configurations;

public sealed class AssetConfiguration : IEntityTypeConfiguration<Asset>
{
    public void Configure(EntityTypeBuilder<Asset> builder)
    {
        builder.ToTable("Assets", table =>
        {
            table.HasCheckConstraint(
                "CK_Assets_DecimalsNonNegative",
                "\"Decimals\" IS NULL OR \"Decimals\" >= 0");
        });

        builder.HasKey(asset => asset.Id);

        builder.Property(asset => asset.CanonicalKey)
            .HasConversion(key => key.Value, value => CanonicalKey.FromPersisted(value))
            .IsRequired()
            .HasMaxLength(512);

        builder.Property(asset => asset.AssetType)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(asset => asset.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(asset => asset.Symbol)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(asset => asset.ContractAddress)
            .HasConversion(
                address => address == null ? null : address.Value,
                value => value == null ? null : ContractAddress.FromPersisted(value))
            .HasMaxLength(200);

        builder.Property(asset => asset.MintAddress)
            .HasConversion(
                address => address == null ? null : address.Value,
                value => value == null ? null : MintAddress.FromPersisted(value))
            .HasMaxLength(200);

        builder.Property(asset => asset.MetadataSource)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(asset => asset.CreatedAt)
            .IsRequired();

        builder.Property(asset => asset.UpdatedAt)
            .IsRequired();

        builder.HasIndex(asset => asset.CanonicalKey)
            .IsUnique();

        builder.HasIndex(asset => asset.NetworkId);

        builder.HasOne<Network>()
            .WithMany()
            .HasForeignKey(asset => asset.NetworkId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
