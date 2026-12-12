using CryptoTaxBR.Domain.Owners;
using CryptoTaxBR.Domain.Reconciliation;
using CryptoTaxBR.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CryptoTaxBR.Infrastructure.Persistence.Configurations;

public sealed class TransferMatchConfiguration : IEntityTypeConfiguration<TransferMatch>
{
    public void Configure(EntityTypeBuilder<TransferMatch> builder)
    {
        builder.ToTable("TransferMatches");

        builder.HasKey(match => match.Id);

        builder.Property(match => match.Status)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(match => match.MatchMethod)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(match => match.ConfidenceScore)
            .HasPrecision(38, 18);

        builder.Property(match => match.EvidenceJson)
            .HasColumnType("text");

        builder.Property(match => match.ReviewerNotes)
            .HasMaxLength(2000);

        builder.HasIndex(match => match.OwnerId);
        builder.HasIndex(match => match.OutgoingTransactionId);
        builder.HasIndex(match => match.IncomingTransactionId);

        builder.HasOne<OwnerProfile>()
            .WithMany()
            .HasForeignKey(match => match.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Transaction>()
            .WithMany()
            .HasForeignKey(match => match.OutgoingTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Transaction>()
            .WithMany()
            .HasForeignKey(match => match.IncomingTransactionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}