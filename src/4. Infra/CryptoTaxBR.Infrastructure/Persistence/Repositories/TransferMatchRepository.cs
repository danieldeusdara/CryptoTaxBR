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

    public async Task<IReadOnlyList<TransferMatch>> ListByOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken) =>
        await dbContext.TransferMatches
            .Where(match => match.OwnerId == ownerId)
            .OrderByDescending(match => match.ConfidenceScore)
            .ThenByDescending(match => match.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TransferMatch>> ListPendingReviewByOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken) =>
        await dbContext.TransferMatches
            .Where(match => match.OwnerId == ownerId
                && (match.Status == TransferMatchStatus.Suggested
                    || match.Status == TransferMatchStatus.NeedsReview))
            .OrderByDescending(match => match.ConfidenceScore)
            .ThenBy(match => match.Id)
            .ToListAsync(cancellationToken);

    public Task<TransferMatch?> GetByIdForOwnerForUpdateAsync(
        Guid ownerId,
        Guid matchId,
        CancellationToken cancellationToken) =>
        dbContext.TransferMatches
            .FirstOrDefaultAsync(
                match => match.OwnerId == ownerId && match.Id == matchId,
                cancellationToken);

    public Task AddRangeAsync(IEnumerable<TransferMatch> matches, CancellationToken cancellationToken) =>
        dbContext.TransferMatches.AddRangeAsync(matches, cancellationToken);
}