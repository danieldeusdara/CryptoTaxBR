using CryptoTaxBR.Domain.Accounting;
using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Owners;
using CryptoTaxBR.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CryptoTaxBR.Infrastructure.Persistence.Configurations;

public sealed class AccountingCalculationRunConfiguration : IEntityTypeConfiguration<AccountingCalculationRun>
{
    public void Configure(EntityTypeBuilder<AccountingCalculationRun> builder)
    {
        builder.ToTable("AccountingCalculationRuns");
        builder.HasKey(run => run.Id);

        builder.Property(run => run.PolicyVersion).IsRequired().HasMaxLength(80);
        builder.Property(run => run.TotalRealizedResultBrl).HasPrecision(38, 8);
        builder.Property(run => run.Status).HasConversion<string>().IsRequired().HasMaxLength(32);

        builder.HasIndex(run => run.OwnerId);
        builder.HasIndex(run => new { run.OwnerId, run.CalculatedAt });

        builder.HasOne<OwnerProfile>()
            .WithMany()
            .HasForeignKey(run => run.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AcquisitionLotConfiguration : IEntityTypeConfiguration<AcquisitionLot>
{
    public void Configure(EntityTypeBuilder<AcquisitionLot> builder)
    {
        builder.ToTable("AcquisitionLots");
        builder.HasKey(lot => lot.Id);

        builder.Property(lot => lot.QuantityAcquired).HasPrecision(38, 18).IsRequired();
        builder.Property(lot => lot.QuantityRemaining).HasPrecision(38, 18).IsRequired();
        builder.Property(lot => lot.CostBasisBrl).HasPrecision(38, 8);
        builder.Property(lot => lot.CostBasisStatus).HasConversion<string>().IsRequired().HasMaxLength(32);
        builder.Property(lot => lot.AcquisitionClassification).HasMaxLength(80);
        builder.Property(lot => lot.AccountingPolicyVersion).IsRequired().HasMaxLength(80);

        builder.HasIndex(lot => lot.OwnerId);
        builder.HasIndex(lot => lot.CalculationRunId);
        builder.HasIndex(lot => new { lot.CalculationRunId, lot.AssetId }).IsUnique();

        builder.HasOne<OwnerProfile>().WithMany().HasForeignKey(lot => lot.OwnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Asset>().WithMany().HasForeignKey(lot => lot.AssetId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AccountingCalculationRun>().WithMany().HasForeignKey(lot => lot.CalculationRunId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Transaction>().WithMany().HasForeignKey(lot => lot.OriginTransactionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DisposalConfiguration : IEntityTypeConfiguration<Disposal>
{
    public void Configure(EntityTypeBuilder<Disposal> builder)
    {
        builder.ToTable("Disposals");
        builder.HasKey(disposal => disposal.Id);

        builder.Property(disposal => disposal.QuantityDisposed).HasPrecision(38, 18).IsRequired();
        builder.Property(disposal => disposal.ProceedsBrl).HasPrecision(38, 8);
        builder.Property(disposal => disposal.ProceedsStatus).HasConversion<string>().IsRequired().HasMaxLength(32);
        builder.Property(disposal => disposal.AccountingPolicyVersion).IsRequired().HasMaxLength(80);
        builder.Property(disposal => disposal.CalculationStatus).HasConversion<string>().IsRequired().HasMaxLength(32);

        builder.HasIndex(disposal => disposal.OwnerId);
        builder.HasIndex(disposal => disposal.CalculationRunId);
        builder.HasIndex(disposal => disposal.TransactionId);

        builder.HasOne<OwnerProfile>().WithMany().HasForeignKey(disposal => disposal.OwnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Asset>().WithMany().HasForeignKey(disposal => disposal.AssetId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AccountingCalculationRun>().WithMany().HasForeignKey(disposal => disposal.CalculationRunId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Transaction>().WithMany().HasForeignKey(disposal => disposal.TransactionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LotAllocationConfiguration : IEntityTypeConfiguration<LotAllocation>
{
    public void Configure(EntityTypeBuilder<LotAllocation> builder)
    {
        builder.ToTable("LotAllocations");
        builder.HasKey(allocation => allocation.Id);

        builder.Property(allocation => allocation.QuantityAllocated).HasPrecision(38, 18).IsRequired();
        builder.Property(allocation => allocation.CostAllocatedBrl).HasPrecision(38, 8).IsRequired();
        builder.Property(allocation => allocation.AllocationMethod).HasConversion<string>().IsRequired().HasMaxLength(32);

        builder.HasIndex(allocation => allocation.DisposalId);

        builder.HasOne<Disposal>().WithMany().HasForeignKey(allocation => allocation.DisposalId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AcquisitionLot>().WithMany().HasForeignKey(allocation => allocation.AcquisitionLotId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RealizedGainLossConfiguration : IEntityTypeConfiguration<RealizedGainLoss>
{
    public void Configure(EntityTypeBuilder<RealizedGainLoss> builder)
    {
        builder.ToTable("RealizedGainLosses");
        builder.HasKey(item => item.Id);

        builder.Property(item => item.Quantity).HasPrecision(38, 18).IsRequired();
        builder.Property(item => item.CostAllocatedBrl).HasPrecision(38, 8).IsRequired();
        builder.Property(item => item.ProceedsBrl).HasPrecision(38, 8);
        builder.Property(item => item.RealizedResultBrl).HasPrecision(38, 8).IsRequired();
        builder.Property(item => item.AccountingPolicyVersion).IsRequired().HasMaxLength(80);

        builder.HasIndex(item => item.OwnerId);
        builder.HasIndex(item => item.CalculationRunId);
        builder.HasIndex(item => item.TransactionId);

        builder.HasOne<OwnerProfile>().WithMany().HasForeignKey(item => item.OwnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Asset>().WithMany().HasForeignKey(item => item.AssetId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AccountingCalculationRun>().WithMany().HasForeignKey(item => item.CalculationRunId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Disposal>().WithMany().HasForeignKey(item => item.DisposalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Transaction>().WithMany().HasForeignKey(item => item.TransactionId).OnDelete(DeleteBehavior.Restrict);
    }
}