using CryptoTaxBR.Domain.Assets;

namespace CryptoTaxBR.Application.Abstractions.Persistence;

public interface IAssetRepository
{
    Task<Asset?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Asset?> GetByCanonicalKeyAsync(CanonicalKey canonicalKey, CancellationToken cancellationToken);

    Task<IReadOnlyList<Asset>> ListAsync(CancellationToken cancellationToken);

    Task AddAsync(Asset asset, CancellationToken cancellationToken);

    Task UpdateAsync(Asset asset, CancellationToken cancellationToken);
}
