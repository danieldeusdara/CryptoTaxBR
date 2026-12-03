using CryptoTaxBR.Domain.Owners;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CryptoTaxBR.Infrastructure.Persistence.Configurations;

public sealed class OwnerProfileConfiguration : IEntityTypeConfiguration<OwnerProfile>
{
    public void Configure(EntityTypeBuilder<OwnerProfile> builder)
    {
        builder.ToTable("OwnerProfiles", table =>
        {
            table.HasCheckConstraint(
                "CK_OwnerProfiles_ReportingCurrency",
                "\"ReportingCurrency\" = 'BRL'");
            table.HasCheckConstraint(
                "CK_OwnerProfiles_ReportingTimezone",
                "\"ReportingTimezone\" = 'America/Sao_Paulo'");
        });

        builder.HasKey(owner => owner.Id);

        builder.Property(owner => owner.DisplayName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(owner => owner.CountryCode)
            .IsRequired()
            .HasMaxLength(2)
            .IsFixedLength();

        builder.Property(owner => owner.TaxResidence)
            .HasMaxLength(200);

        builder.Property(owner => owner.ReportingCurrency)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(owner => owner.ReportingTimezone)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(owner => owner.CreatedAt)
            .IsRequired();
    }
}
