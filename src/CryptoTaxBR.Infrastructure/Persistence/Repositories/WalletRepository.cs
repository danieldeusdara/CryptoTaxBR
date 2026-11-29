using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Wallets;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.Infrastructure.Persistence.Repositories;

public sealed class WalletRepository(AppDbContext dbContext) : IWalletRepository
{
    public Task<Wallet?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Wallets
            .Include(wallet => wallet.Addresses)
            .FirstOrDefaultAsync(wallet => wallet.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Wallet>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var items = await dbContext.Wallets
            .AsNoTracking()
            .Include(wallet => wallet.Addresses)
            .Where(wallet => wallet.OwnerId == ownerId)
            .OrderBy(wallet => wallet.Name)
            .ThenBy(wallet => wallet.Id)
            .ToListAsync(cancellationToken);

        return items;
    }

    public Task<bool> AddressExistsOnNetworkAsync(
        Guid networkId,
        string normalizedAddress,
        CancellationToken cancellationToken)
    {
        var address = PublicAddress.FromPersisted(normalizedAddress);
        return dbContext.WalletAddresses.AnyAsync(
            item => item.NetworkId == networkId && item.Address == address,
            cancellationToken);
    }

    public Task AddAsync(Wallet wallet, CancellationToken cancellationToken) =>
        dbContext.Wallets.AddAsync(wallet, cancellationToken).AsTask();

    public Task UpdateAsync(Wallet wallet, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(wallet);
        if (dbContext.Entry(wallet).State == EntityState.Detached)
        {
            dbContext.Wallets.Update(wallet);
        }

        return Task.CompletedTask;
    }
}
