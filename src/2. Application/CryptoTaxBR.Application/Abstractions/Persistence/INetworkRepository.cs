using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Application.Abstractions.Persistence;

public interface INetworkRepository
{
    Task<Network?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Network?> GetByKeyAsync(NetworkKey networkKey, CancellationToken cancellationToken);

    Task<IReadOnlyList<Network>> ListAsync(CancellationToken cancellationToken);

    Task AddAsync(Network network, CancellationToken cancellationToken);

    Task UpdateAsync(Network network, CancellationToken cancellationToken);
}
