using CryptoTaxBR.Domain.Owners;
using CryptoTaxBR.Domain.Reporting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CryptoTaxBR.Infrastructure.Persistence.Configurations;

public sealed class MonthlyTaxSummaryConfiguration : IEntityTypeConfiguration<MonthlyTaxSummary>
{
    public void Configure(EntityTypeBuilder<MonthlyTaxSummary> builder)
    {
        builder.ToTable("MonthlyTaxSummaries", table =>
        {
            table.HasCheckConstraint(
                "CK_MonthlyTaxSummaries_Month",
                "\"Month\" >= 1 AND \"Month\" <= 12");
            table.HasCheckConstraint(
                "CK_MonthlyTaxSummaries_Year",
                "\"Year\" >= 2000 AND \"Year\" <= 9999");
            table.HasCheckConstraint(
                "CK_MonthlyTaxSummaries_NationalNonNegative",
                "\"TotalDisposalsNationalBrl\" >= 0 AND \"TransactionCountNational\" >= 0 AND \"TotalFeesNationalBrl\" >= 0 AND \"TaxRateNational\" >= 0 AND \"TaxDueNationalBrl\" >= 0");
            table.HasCheckConstraint(
                "CK_MonthlyTaxSummaries_ExteriorNonNegative",
                "\"TotalDisposalsExteriorBrl\" >= 0 AND \"TransactionCountExterior\" >= 0 AND \"TotalFeesExteriorBrl\" >= 0 AND \"TaxDueExteriorBrl\" >= 0");
            table.HasCheckConstraint(
                "CK_MonthlyTaxSummaries_In2291NonNegative",
                "(\"BaseIn2291ExchangeBrl\" IS NULL OR \"BaseIn2291ExchangeBrl\" >= 0) AND (\"BaseIn2291BlockchainBrl\" IS NULL OR \"BaseIn2291BlockchainBrl\" >= 0)");
        });

        builder.HasKey(summary => summary.Id);

        builder.Property(summary => summary.Status)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(summary => summary.GcapDocumentId)
            .HasMaxLength(200);

        builder.Property(summary => summary.DarfDocumentId)
            .HasMaxLength(200);

        builder.Property(summary => summary.BaseIn2291ExchangeBrl)
            .HasPrecision(38, 18);

        builder.Property(summary => summary.BaseIn2291BlockchainBrl)
            .HasPrecision(38, 18);

        builder.HasIndex(summary => new { summary.OwnerId, summary.Year, summary.Month })
            .IsUnique();

        builder.HasOne<OwnerProfile>()
            .WithMany()
            .HasForeignKey(summary => summary.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}