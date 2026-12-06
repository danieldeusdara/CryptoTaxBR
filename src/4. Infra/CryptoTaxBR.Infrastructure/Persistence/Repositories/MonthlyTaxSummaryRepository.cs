using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Reporting;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.Infrastructure.Persistence.Repositories;

public sealed class MonthlyTaxSummaryRepository(AppDbContext dbContext) : IMonthlyTaxSummaryRepository
{
    public Task<MonthlyTaxSummary?> GetByPeriodAsync(
        Guid ownerId,
        int year,
        int month,
        CancellationToken cancellationToken) =>
        dbContext.MonthlyTaxSummaries.FirstOrDefaultAsync(
            summary => summary.OwnerId == ownerId && summary.Year == year && summary.Month == month,
            cancellationToken);

    public async Task<IReadOnlyList<MonthlyTaxSummary>> ListByOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        var items = await dbContext.MonthlyTaxSummaries
            .AsNoTracking()
            .Where(summary => summary.OwnerId == ownerId)
            .OrderByDescending(summary => summary.Year)
            .ThenByDescending(summary => summary.Month)
            .ToListAsync(cancellationToken);

        return items;
    }

    public Task AddAsync(MonthlyTaxSummary summary, CancellationToken cancellationToken) =>
        dbContext.MonthlyTaxSummaries.AddAsync(summary, cancellationToken).AsTask();

    public Task UpdateAsync(MonthlyTaxSummary summary, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(summary);
        if (dbContext.Entry(summary).State == EntityState.Detached)
        {
            dbContext.MonthlyTaxSummaries.Update(summary);
        }

        return Task.CompletedTask;
    }
}