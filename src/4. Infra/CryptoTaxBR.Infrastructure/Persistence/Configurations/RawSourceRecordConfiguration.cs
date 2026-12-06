using CryptoTaxBR.Domain.Imports;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CryptoTaxBR.Infrastructure.Persistence.Configurations;

public sealed class RawSourceRecordConfiguration : IEntityTypeConfiguration<RawSourceRecord>
{
    public void Configure(EntityTypeBuilder<RawSourceRecord> builder)
    {
        builder.ToTable("RawSourceRecords");

        builder.HasKey(record => record.Id);

        builder.Property(record => record.SourceRecordId)
            .HasMaxLength(200);

        builder.Property(record => record.PayloadJson)
            .IsRequired();

        builder.Property(record => record.PayloadHash)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(record => record.ProcessingStatus)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(record => record.ErrorCode)
            .HasMaxLength(80);

        builder.Property(record => record.ErrorMessage)
            .HasMaxLength(2000);

        builder.Property(record => record.ReceivedAt)
            .IsRequired();

        builder.HasIndex(record => new { record.ImportBatchId, record.PayloadHash })
            .IsUnique();

        builder.HasIndex(record => new { record.ImportBatchId, record.RowNumber });

        builder.HasOne<ImportBatch>()
            .WithMany()
            .HasForeignKey(record => record.ImportBatchId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}