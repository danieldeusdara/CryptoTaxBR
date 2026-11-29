using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Application.Abstractions.Persistence;

public interface IWalletRepository
{
    Task<Wallet?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Wallet>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<bool> AddressExistsOnNetworkAsync(
        Guid networkId,
        string normalizedAddress,
        CancellationToken cancellationToken);

    Task AddAsync(Wallet wallet, CancellationToken cancellationToken);

    Task UpdateAsync(Wallet wallet, CancellationToken cancellationToken);
}
