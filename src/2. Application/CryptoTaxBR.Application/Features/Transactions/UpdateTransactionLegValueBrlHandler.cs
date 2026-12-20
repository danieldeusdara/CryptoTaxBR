using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Assets;

namespace CryptoTaxBR.Application.Features.Transactions;

public sealed class UpdateTransactionLegValueBrlHandler(
    ITransactionRepository transactions,
    IAssetRepository assets,
    IUnitOfWork unitOfWork)
{
    public Task<Result<UpdateTransactionLegValueBrlResponse>> HandleAsync(
        UpdateTransactionLegValueBrlCommand command,
        CancellationToken cancellationToken) =>
        Result<UpdateTransactionLegValueBrlResponse>.CatchDomainAsync(
            () => HandleCoreAsync(command, cancellationToken));

    private async Task<Result<UpdateTransactionLegValueBrlResponse>> HandleCoreAsync(
        UpdateTransactionLegValueBrlCommand command,
        CancellationToken cancellationToken)
    {
        if (command.ValueBrl <= 0m)
        {
            return Result<UpdateTransactionLegValueBrlResponse>.Failure(
                "ValueBrlInvalid",
                "Informe um valor em reais maior que zero.");
        }

        var transaction = await transactions.GetByIdForOwnerForUpdateAsync(
            command.OwnerId,
            command.TransactionId,
            cancellationToken);
        if (transaction is null)
        {
            return Result<UpdateTransactionLegValueBrlResponse>.Failure(
                "TransactionNotFound",
                "Transação não encontrada.");
        }

        var leg = transaction.Legs.FirstOrDefault(item => item.Id == command.LegId);
        if (leg is null)
        {
            return Result<UpdateTransactionLegValueBrlResponse>.Failure(
                "LegNotFound",
                "Perna da transação não encontrada.");
        }

        var assetList = await assets.ListAsync(cancellationToken);
        var assetsById = assetList.ToDictionary(asset => asset.Id);
        if (!assetsById.TryGetValue(leg.AssetId, out var asset) || asset.AssetType == AssetType.Fiat)
        {
            return Result<UpdateTransactionLegValueBrlResponse>.Failure(
                "LegNotEligible",
                "Somente pernas de criptoativos podem receber valor manual em reais.");
        }

        transaction.ApplyManualLegValueBrl(command.LegId, command.ValueBrl);
        await transactions.UpdateAsync(transaction, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<UpdateTransactionLegValueBrlResponse>.Success(
            new UpdateTransactionLegValueBrlResponse(command.LegId, command.ValueBrl));
    }
}