using CryptoTaxBR.Domain.Reporting;

namespace CryptoTaxBR.Application.Abstractions.Persistence;

public interface IMonthlyTaxSummaryRepository
{
    Task<MonthlyTaxSummary?> GetByPeriodAsync(
        Guid ownerId,
        int year,
        int month,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MonthlyTaxSummary>> ListByOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken);

    Task AddAsync(MonthlyTaxSummary summary, CancellationToken cancellationToken);

    Task UpdateAsync(MonthlyTaxSummary summary, CancellationToken cancellationToken);
}