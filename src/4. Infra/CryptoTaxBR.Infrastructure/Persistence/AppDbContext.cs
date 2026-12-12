using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Networks;
using CryptoTaxBR.Domain.Owners;
using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Accounting;
using CryptoTaxBR.Domain.Reconciliation;
using CryptoTaxBR.Domain.Reporting;
using CryptoTaxBR.Domain.Transactions;
using CryptoTaxBR.Domain.Wallets;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<OwnerProfile> OwnerProfiles => Set<OwnerProfile>();

    public DbSet<Network> Networks => Set<Network>();

    public DbSet<Asset> Assets => Set<Asset>();

    public DbSet<Wallet> Wallets => Set<Wallet>();

    public DbSet<WalletAddress> WalletAddresses => Set<WalletAddress>();

    public DbSet<MonthlyTaxSummary> MonthlyTaxSummaries => Set<MonthlyTaxSummary>();

    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();

    public DbSet<RawSourceRecord> RawSourceRecords => Set<RawSourceRecord>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    public DbSet<TransactionLeg> TransactionLegs => Set<TransactionLeg>();

    public DbSet<TransferMatch> TransferMatches => Set<TransferMatch>();

    public DbSet<AccountingCalculationRun> AccountingCalculationRuns => Set<AccountingCalculationRun>();

    public DbSet<AcquisitionLot> AcquisitionLots => Set<AcquisitionLot>();

    public DbSet<Disposal> Disposals => Set<Disposal>();

    public DbSet<LotAllocation> LotAllocations => Set<LotAllocation>();

    public DbSet<RealizedGainLoss> RealizedGainLosses => Set<RealizedGainLoss>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(38, 18);
        configurationBuilder.Properties<decimal?>().HavePrecision(38, 18);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
