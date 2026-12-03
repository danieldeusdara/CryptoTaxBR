using CryptoTaxBR.Domain.Networks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CryptoTaxBR.Infrastructure.Persistence.Configurations;

public sealed class NetworkConfiguration : IEntityTypeConfiguration<Network>
{
    public void Configure(EntityTypeBuilder<Network> builder)
    {
        builder.ToTable("Networks");
        builder.HasKey(network => network.Id);

        builder.Property(network => network.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(network => network.NetworkKey)
            .HasConversion(key => key.Value, value => NetworkKey.FromPersisted(value))
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(network => network.Family)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(network => network.ChainId);

        builder.Property(network => network.ExplorerBaseUrl)
            .HasMaxLength(500);

        builder.Property(network => network.IsActive)
            .IsRequired();

        builder.HasIndex(network => network.NetworkKey)
            .IsUnique();
    }
}
