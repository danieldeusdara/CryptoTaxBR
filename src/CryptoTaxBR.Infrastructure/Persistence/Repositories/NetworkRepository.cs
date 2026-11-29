using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Networks;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.Infrastructure.Persistence.Repositories;

public sealed class NetworkRepository(AppDbContext dbContext) : INetworkRepository
{
    public Task<Network?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Networks.FirstOrDefaultAsync(network => network.Id == id, cancellationToken);

    public Task<Network?> GetByKeyAsync(NetworkKey networkKey, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(networkKey);
        return dbContext.Networks.FirstOrDefaultAsync(
            network => network.NetworkKey == networkKey,
            cancellationToken);
    }

    public async Task<IReadOnlyList<Network>> ListAsync(CancellationToken cancellationToken)
    {
        var items = await dbContext.Networks
            .AsNoTracking()
            .OrderBy(network => network.Name)
            .ThenBy(network => network.Id)
            .ToListAsync(cancellationToken);

        return items;
    }

    public Task AddAsync(Network network, CancellationToken cancellationToken) =>
        dbContext.Networks.AddAsync(network, cancellationToken).AsTask();

    public Task UpdateAsync(Network network, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(network);
        if (dbContext.Entry(network).State == EntityState.Detached)
        {
            dbContext.Networks.Update(network);
        }

        return Task.CompletedTask;
    }
}
