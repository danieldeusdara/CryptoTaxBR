using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Accounting;

public sealed class RealizedGainLoss : Entity
{
    private RealizedGainLoss()
    {
    }

    private RealizedGainLoss(
        Guid id,
        Guid ownerId,
        Guid calculationRunId,
        Guid transactionId,
        Guid disposalId,
        Guid assetId,
        decimal quantity,
        decimal costAllocatedBrl,
        decimal? proceedsBrl,
        decimal realizedResultBrl,
        string accountingPolicyVersion,
        DateTimeOffset effectiveAt,
        DateTimeOffset createdAt)
        : base(id)
    {
        OwnerId = ownerId;
        CalculationRunId = calculationRunId;
        TransactionId = transactionId;
        DisposalId = disposalId;
        AssetId = assetId;
        Quantity = quantity;
        CostAllocatedBrl = costAllocatedBrl;
        ProceedsBrl = proceedsBrl;
        RealizedResultBrl = realizedResultBrl;
        AccountingPolicyVersion = accountingPolicyVersion;
        EffectiveAt = effectiveAt;
        CreatedAt = createdAt;
    }

    public Guid OwnerId { get; private set; }

    public Guid CalculationRunId { get; private set; }

    public Guid TransactionId { get; private set; }

    public Guid DisposalId { get; private set; }

    public Guid AssetId { get; private set; }

    public decimal Quantity { get; private set; }

    public decimal CostAllocatedBrl { get; private set; }

    public decimal? ProceedsBrl { get; private set; }

    public decimal RealizedResultBrl { get; private set; }

    public string AccountingPolicyVersion { get; private set; } = null!;

    public DateTimeOffset EffectiveAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static RealizedGainLoss FromDisposal(
        Guid id,
        Guid ownerId,
        Guid calculationRunId,
        Disposal disposal,
        LotAllocation allocation,
        DateTimeOffset createdAt)
    {
        var proceeds = disposal.ProceedsBrl ?? 0m;
        var realized = proceeds - allocation.CostAllocatedBrl;

        return new RealizedGainLoss(
            id,
            ownerId,
            calculationRunId,
            disposal.TransactionId,
            disposal.Id,
            disposal.AssetId,
            disposal.QuantityDisposed,
            allocation.CostAllocatedBrl,
            disposal.ProceedsBrl,
            realized,
            disposal.AccountingPolicyVersion,
            disposal.DisposalDate,
            createdAt);
    }
}