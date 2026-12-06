using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Owners;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.Infrastructure.Persistence.Repositories;

public sealed class OwnerProfileRepository(AppDbContext dbContext) : IOwnerProfileRepository
{
    public Task<OwnerProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.OwnerProfiles.FirstOrDefaultAsync(owner => owner.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.OwnerProfiles.AnyAsync(owner => owner.Id == id, cancellationToken);

    public Task AddAsync(OwnerProfile ownerProfile, CancellationToken cancellationToken) =>
        dbContext.OwnerProfiles.AddAsync(ownerProfile, cancellationToken).AsTask();

    public async Task<IReadOnlyList<OwnerProfile>> ListAsync(CancellationToken cancellationToken)
    {
        var items = await dbContext.OwnerProfiles
            .AsNoTracking()
            .OrderBy(owner => owner.DisplayName)
            .ThenBy(owner => owner.Id)
            .ToListAsync(cancellationToken);

        return items;
    }
}
