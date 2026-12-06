using CryptoTaxBR.Domain.Owners;

namespace CryptoTaxBR.Application.Abstractions.Persistence;

public interface IOwnerProfileRepository
{
    Task<OwnerProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(OwnerProfile ownerProfile, CancellationToken cancellationToken);

    Task<IReadOnlyList<OwnerProfile>> ListAsync(CancellationToken cancellationToken);
}
