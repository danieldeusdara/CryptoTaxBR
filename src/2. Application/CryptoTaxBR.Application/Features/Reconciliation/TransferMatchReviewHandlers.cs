using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Reconciliation;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Reconciliation;

public sealed class ListTransferMatchSuggestionsHandler(
    ITransferMatchRepository transferMatches,
    ITransactionRepository transactions,
    IAssetRepository assets,
    IWalletRepository wallets)
{
    public async Task<Result<IReadOnlyList<TransferMatchSuggestionResponse>>> HandleAsync(
        ListTransferMatchSuggestionsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var pending = await transferMatches.ListPendingReviewByOwnerAsync(query.OwnerId, cancellationToken);
        if (pending.Count == 0)
        {
            return Result<IReadOnlyList<TransferMatchSuggestionResponse>>.Success([]);
        }

        var transactionIds = pending
            .SelectMany(match => new[] { match.OutgoingTransactionId, match.IncomingTransactionId })
            .Distinct()
            .ToList();

        var transactionList = await transactions.GetByIdsAsync(query.OwnerId, transactionIds, cancellationToken);
        var transactionById = transactionList.ToDictionary(transaction => transaction.Id);

        var assetSymbols = (await assets.ListAsync(cancellationToken))
            .ToDictionary(asset => asset.Id, asset => asset.Symbol);
        var walletNames = (await wallets.ListByOwnerAsync(query.OwnerId, cancellationToken))
            .ToDictionary(wallet => wallet.Id, wallet => wallet.Name);

        var responses = pending
            .Select(match => ToResponse(match, transactionById, assetSymbols, walletNames))
            .ToList();

        return Result<IReadOnlyList<TransferMatchSuggestionResponse>>.Success(responses);
    }

    private static TransferMatchSuggestionResponse ToResponse(
        TransferMatch match,
        IReadOnlyDictionary<Guid, Transaction> transactionById,
        IReadOnlyDictionary<Guid, string> assetSymbols,
        IReadOnlyDictionary<Guid, string> walletNames)
    {
        transactionById.TryGetValue(match.OutgoingTransactionId, out var outgoing);
        transactionById.TryGetValue(match.IncomingTransactionId, out var incoming);

        return new TransferMatchSuggestionResponse(
            match.Id,
            FormatStatus(match.Status),
            match.ConfidenceScore,
            match.MatchMethod.ToString(),
            BuildLegSummary(outgoing, LegDirection.Out, assetSymbols, walletNames),
            BuildLegSummary(incoming, LegDirection.In, assetSymbols, walletNames),
            TransferMatchEvidenceReader.ReadReasons(match.EvidenceJson));
    }

    private static TransferMatchLegSummaryResponse BuildLegSummary(
        Transaction? transaction,
        LegDirection expectedDirection,
        IReadOnlyDictionary<Guid, string> assetSymbols,
        IReadOnlyDictionary<Guid, string> walletNames)
    {
        if (transaction is null)
        {
            return new TransferMatchLegSummaryResponse(
                Guid.Empty,
                DateTimeOffset.MinValue,
                "—",
                null,
                "—",
                0m,
                null);
        }

        var leg = transaction.Legs.FirstOrDefault(item => item.Direction == expectedDirection)
            ?? transaction.Legs.FirstOrDefault();
        var symbol = leg is null
            ? "—"
            : assetSymbols.TryGetValue(leg.AssetId, out var assetSymbol) ? assetSymbol : "desconhecido";
        var walletName = transaction.AccountId is Guid walletId
            && walletNames.TryGetValue(walletId, out var name)
            ? name
            : null;

        return new TransferMatchLegSummaryResponse(
            transaction.Id,
            transaction.OccurredAt,
            transaction.TransactionType.ToString(),
            walletName,
            symbol,
            leg?.Quantity ?? 0m,
            transaction.TransactionHash);
    }

    private static string FormatStatus(TransferMatchStatus status) => status switch
    {
        TransferMatchStatus.Suggested => "Sugerido",
        TransferMatchStatus.NeedsReview => "Revisão necessária",
        TransferMatchStatus.Accepted => "Aceito",
        TransferMatchStatus.Rejected => "Rejeitado",
        TransferMatchStatus.Unmatched => "Sem par",
        _ => status.ToString(),
    };
}

public sealed class AcceptTransferMatchHandler(
    ITransferMatchRepository transferMatches,
    ITransactionRepository transactions,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public Task<Result<ReviewTransferMatchResponse>> HandleAsync(
        AcceptTransferMatchCommand command,
        CancellationToken cancellationToken) =>
        Result<ReviewTransferMatchResponse>.CatchDomainAsync(
            () => AcceptAsync(command, cancellationToken));

    private async Task<Result<ReviewTransferMatchResponse>> AcceptAsync(
        AcceptTransferMatchCommand command,
        CancellationToken cancellationToken)
    {
        var match = await transferMatches.GetByIdForOwnerForUpdateAsync(
            command.OwnerId,
            command.MatchId,
            cancellationToken);

        if (match is null)
        {
            return Result<ReviewTransferMatchResponse>.Failure(
                "TransferMatchNotFound",
                "Sugestão de OwnTransfer não encontrada.");
        }

        if (match.Status is TransferMatchStatus.Accepted)
        {
            return Result<ReviewTransferMatchResponse>.Success(
                new ReviewTransferMatchResponse(match.Id, "Aceito"));
        }

        var now = timeProvider.GetUtcNow();
        match.Accept(now, command.ReviewerNotes);

        var affected = await transactions.GetByIdsAsync(
            command.OwnerId,
            [match.OutgoingTransactionId, match.IncomingTransactionId],
            cancellationToken);

        foreach (var transaction in affected)
        {
            transaction.MarkAsOwnTransferReconciled(match.ConfidenceScore);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ReviewTransferMatchResponse>.Success(
            new ReviewTransferMatchResponse(match.Id, "Aceito"));
    }
}

public sealed class RejectTransferMatchHandler(
    ITransferMatchRepository transferMatches,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public Task<Result<ReviewTransferMatchResponse>> HandleAsync(
        RejectTransferMatchCommand command,
        CancellationToken cancellationToken) =>
        Result<ReviewTransferMatchResponse>.CatchDomainAsync(
            () => RejectAsync(command, cancellationToken));

    private async Task<Result<ReviewTransferMatchResponse>> RejectAsync(
        RejectTransferMatchCommand command,
        CancellationToken cancellationToken)
    {
        var match = await transferMatches.GetByIdForOwnerForUpdateAsync(
            command.OwnerId,
            command.MatchId,
            cancellationToken);

        if (match is null)
        {
            return Result<ReviewTransferMatchResponse>.Failure(
                "TransferMatchNotFound",
                "Sugestão de OwnTransfer não encontrada.");
        }

        if (match.Status is TransferMatchStatus.Rejected)
        {
            return Result<ReviewTransferMatchResponse>.Success(
                new ReviewTransferMatchResponse(match.Id, "Rejeitado"));
        }

        match.Reject(timeProvider.GetUtcNow(), command.ReviewerNotes);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ReviewTransferMatchResponse>.Success(
            new ReviewTransferMatchResponse(match.Id, "Rejeitado"));
    }
}