using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Owners;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CryptoTaxBR.Infrastructure.Persistence.Configurations;

public sealed class ImportBatchConfiguration : IEntityTypeConfiguration<ImportBatch>
{
    public void Configure(EntityTypeBuilder<ImportBatch> builder)
    {
        builder.ToTable("ImportBatches", table =>
        {
            table.HasCheckConstraint(
                "CK_ImportBatches_CountsNonNegative",
                "\"RowCount\" >= 0 AND \"ImportedCount\" >= 0 AND \"DuplicateCount\" >= 0 AND \"ErrorCount\" >= 0 AND \"WarningCount\" >= 0");
        });

        builder.HasKey(batch => batch.Id);

        builder.Property(batch => batch.SourceType)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(batch => batch.SourceKey)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(batch => batch.OriginalFileName)
            .HasMaxLength(260);

        builder.Property(batch => batch.FileHash)
            .HasMaxLength(128);

        builder.Property(batch => batch.ParserVersion)
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(batch => batch.Status)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(batch => batch.SummaryJson)
            .HasMaxLength(8000);

        builder.Property(batch => batch.CreatedAt)
            .IsRequired();

        builder.HasIndex(batch => batch.OwnerId);

        builder.HasOne<OwnerProfile>()
            .WithMany()
            .HasForeignKey(batch => batch.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}