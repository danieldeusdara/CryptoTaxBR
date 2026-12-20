using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Features.Reconciliation;
using CryptoTaxBR.Domain.Reconciliation;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Tests.Reconciliation;

public sealed class AcceptTransferMatchHandlerTests
{
    [Fact]
    public async Task Accept_marks_transactions_as_own_transfer()
    {
        var ownerId = Guid.NewGuid();
        var outgoingId = Guid.NewGuid();
        var incomingId = Guid.NewGuid();
        var match = TransferMatch.CreateForReview(
            Guid.NewGuid(),
            ownerId,
            outgoingId,
            incomingId,
            TransferMatchMethod.AmountTime,
            0.92m,
            """{"reasons":["test"]}""");

        var outgoing = CreateWithdrawal(ownerId, outgoingId);
        var incoming = CreateDeposit(ownerId, incomingId);

        var repository = new FakeTransferMatchRepository(match);
        var transactions = new FakeTransactionRepository(outgoing, incoming);
        var handler = new AcceptTransferMatchHandler(
            repository,
            transactions,
            new FakeUnitOfWork(),
            TimeProvider.System);

        var result = await handler.HandleAsync(
            new AcceptTransferMatchCommand(ownerId, match.Id, ReviewerNotes: null),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(outgoing.IsOwnTransfer);
        Assert.True(incoming.IsOwnTransfer);
        Assert.Equal(TransferMatchStatus.Accepted, match.Status);
    }

    private static Transaction CreateWithdrawal(Guid ownerId, Guid id)
    {
        var now = DateTimeOffset.UtcNow;
        var transaction = Transaction.CreateFromImport(
            id,
            ownerId,
            Guid.NewGuid(),
            null,
            null,
            TransactionType.Withdrawal,
            now,
            now,
            TransactionStatus.Normalized,
            description: null);

        transaction.AddLeg(Guid.NewGuid(), Guid.NewGuid(), LegDirection.Out, 1m);
        return transaction;
    }

    private static Transaction CreateDeposit(Guid ownerId, Guid id)
    {
        var now = DateTimeOffset.UtcNow;
        var transaction = Transaction.CreateFromImport(
            id,
            ownerId,
            Guid.NewGuid(),
            null,
            null,
            TransactionType.Deposit,
            now,
            now,
            TransactionStatus.Normalized,
            description: null);

        transaction.AddLeg(Guid.NewGuid(), Guid.NewGuid(), LegDirection.In, 1m);
        return transaction;
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FakeTransferMatchRepository(TransferMatch match) : ITransferMatchRepository
    {
        public Task<IReadOnlyList<TransferMatch>> ListAcceptedByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TransferMatch>>([]);

        public Task<IReadOnlyList<TransferMatch>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TransferMatch>>([match]);

        public Task<IReadOnlyList<TransferMatch>> ListPendingReviewByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TransferMatch>>([match]);

        public Task<TransferMatch?> GetByIdForOwnerForUpdateAsync(
            Guid ownerId,
            Guid matchId,
            CancellationToken cancellationToken) =>
            Task.FromResult<TransferMatch?>(match.OwnerId == ownerId && match.Id == matchId ? match : null);

        public Task AddRangeAsync(IEnumerable<TransferMatch> matches, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }

    private sealed class FakeTransactionRepository(params Transaction[] items) : ITransactionRepository
    {
        public Task<IReadOnlyList<Transaction>> GetByIdsAsync(
            Guid ownerId,
            IReadOnlyCollection<Guid> transactionIds,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Transaction>>(
                items.Where(transaction => transaction.OwnerId == ownerId && transactionIds.Contains(transaction.Id)).ToList());

        public Task<bool> ExistsByImportBatchAsync(Guid importBatchId, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task AddRangeAsync(IEnumerable<Transaction> transactions, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<IReadOnlyList<OwnTransferLegCandidate>> ListOwnTransferLegCandidatesAsync(
            Guid ownerId,
            CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<IReadOnlyList<Transaction>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<Transaction?> GetByIdForOwnerForUpdateAsync(
            Guid ownerId,
            Guid transactionId,
            CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}