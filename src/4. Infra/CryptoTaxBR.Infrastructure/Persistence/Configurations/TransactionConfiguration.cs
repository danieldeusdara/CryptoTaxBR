using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Owners;
using CryptoTaxBR.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CryptoTaxBR.Infrastructure.Persistence.Configurations;

public sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transactions");

        builder.HasKey(transaction => transaction.Id);

        builder.Property(transaction => transaction.SourceRecordId)
            .HasMaxLength(200);

        builder.Property(transaction => transaction.ExternalId)
            .HasMaxLength(200);

        builder.Property(transaction => transaction.TransactionHash)
            .HasMaxLength(200);

        builder.Property(transaction => transaction.TransactionType)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(transaction => transaction.Status)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(transaction => transaction.AccountingClassification)
            .HasMaxLength(80);

        builder.Property(transaction => transaction.TaxClassification)
            .HasMaxLength(80);

        builder.Property(transaction => transaction.Description)
            .HasMaxLength(1000);

        builder.Property(transaction => transaction.UserNotes)
            .HasMaxLength(2000);

        builder.Property(transaction => transaction.OccurredAt).IsRequired();
        builder.Property(transaction => transaction.IngestedAt).IsRequired();
        builder.Property(transaction => transaction.Version).IsRequired();

        builder.HasIndex(transaction => transaction.OwnerId);
        builder.HasIndex(transaction => transaction.ImportBatchId);
        builder.HasIndex(transaction => new { transaction.ImportBatchId, transaction.ExternalId })
            .IsUnique();

        builder.HasOne<OwnerProfile>()
            .WithMany()
            .HasForeignKey(transaction => transaction.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ImportBatch>()
            .WithMany()
            .HasForeignKey(transaction => transaction.ImportBatchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(transaction => transaction.Legs)
            .WithOne()
            .HasForeignKey(leg => leg.TransactionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(transaction => transaction.Legs)
            .HasField("_legs")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class TransactionLegConfiguration : IEntityTypeConfiguration<TransactionLeg>
{
    public void Configure(EntityTypeBuilder<TransactionLeg> builder)
    {
        builder.ToTable("TransactionLegs");

        builder.HasKey(leg => leg.Id);

        builder.Property(leg => leg.Direction)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(8);

        builder.Property(leg => leg.ValuationStatus)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(leg => leg.Notes)
            .HasMaxLength(1000);

        builder.Property(leg => leg.Quantity)
            .HasPrecision(38, 18)
            .IsRequired();

        builder.Property(leg => leg.ValueBrl)
            .HasPrecision(38, 2);

        builder.HasIndex(leg => leg.TransactionId);

        builder.HasOne<Domain.Assets.Asset>()
            .WithMany()
            .HasForeignKey(leg => leg.AssetId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}