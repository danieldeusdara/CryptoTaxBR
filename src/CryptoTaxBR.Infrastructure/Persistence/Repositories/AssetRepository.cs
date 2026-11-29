using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Assets;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.Infrastructure.Persistence.Repositories;

public sealed class AssetRepository(AppDbContext dbContext) : IAssetRepository
{
    public Task<Asset?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Assets.FirstOrDefaultAsync(asset => asset.Id == id, cancellationToken);

    public Task<Asset?> GetByCanonicalKeyAsync(CanonicalKey canonicalKey, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(canonicalKey);
        return dbContext.Assets.FirstOrDefaultAsync(
            asset => asset.CanonicalKey == canonicalKey,
            cancellationToken);
    }

    public async Task<IReadOnlyList<Asset>> ListAsync(CancellationToken cancellationToken)
    {
        var items = await dbContext.Assets
            .AsNoTracking()
            .OrderBy(asset => asset.Symbol)
            .ThenBy(asset => asset.Name)
            .ThenBy(asset => asset.Id)
            .ToListAsync(cancellationToken);

        return items;
    }

    public Task AddAsync(Asset asset, CancellationToken cancellationToken) =>
        dbContext.Assets.AddAsync(asset, cancellationToken).AsTask();

    public Task UpdateAsync(Asset asset, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(asset);
        if (dbContext.Entry(asset).State == EntityState.Detached)
        {
            dbContext.Assets.Update(asset);
        }

        return Task.CompletedTask;
    }
}
