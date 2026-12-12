using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Domain.Reconciliation;
using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.Infrastructure.Persistence.Repositories;

public sealed class TransferMatchRepository(AppDbContext dbContext) : ITransferMatchRepository
{
    public async Task<IReadOnlyList<TransferMatch>> ListAcceptedByOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken) =>
        await dbContext.TransferMatches
            .Where(match => match.OwnerId == ownerId && match.Status == TransferMatchStatus.Accepted)
            .ToListAsync(cancellationToken);

    public Task AddRangeAsync(IEnumerable<TransferMatch> matches, CancellationToken cancellationToken) =>
        dbContext.TransferMatches.AddRangeAsync(matches, cancellationToken);
}