using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Accounting;

/// <summary>
/// Cost pool for weighted-average inventory per asset (single consolidated lot per asset in this policy).
/// </summary>
public sealed class AcquisitionLot : Entity
{
    private AcquisitionLot()
    {
    }

    private AcquisitionLot(
        Guid id,
        Guid ownerId,
        Guid assetId,
        Guid calculationRunId,
        Guid originTransactionId,
        DateTimeOffset acquiredAt,
        decimal quantityAcquired,
        decimal quantityRemaining,
        decimal? costBasisBrl,
        CostBasisStatus costBasisStatus,
        string accountingPolicyVersion,
        DateTimeOffset createdAt)
        : base(id)
    {
        OwnerId = ownerId;
        AssetId = assetId;
        CalculationRunId = calculationRunId;
        OriginTransactionId = originTransactionId;
        AcquiredAt = acquiredAt;
        QuantityAcquired = quantityAcquired;
        QuantityRemaining = quantityRemaining;
        CostBasisBrl = costBasisBrl;
        CostBasisStatus = costBasisStatus;
        AcquisitionClassification = null;
        AccountingPolicyVersion = accountingPolicyVersion;
        CreatedAt = createdAt;
    }

    public Guid OwnerId { get; private set; }

    public Guid AssetId { get; private set; }

    public Guid CalculationRunId { get; private set; }

    public Guid OriginTransactionId { get; private set; }

    public DateTimeOffset AcquiredAt { get; private set; }

    public decimal QuantityAcquired { get; private set; }

    public decimal QuantityRemaining { get; private set; }

    public decimal? CostBasisBrl { get; private set; }

    public CostBasisStatus CostBasisStatus { get; private set; }

    public string? AcquisitionClassification { get; private set; }

    public string AccountingPolicyVersion { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public static AcquisitionLot OpenPool(
        Guid id,
        Guid ownerId,
        Guid assetId,
        Guid calculationRunId,
        Guid originTransactionId,
        DateTimeOffset acquiredAt,
        string accountingPolicyVersion,
        DateTimeOffset createdAt) =>
        new(
            id,
            ownerId,
            assetId,
            calculationRunId,
            originTransactionId,
            acquiredAt,
            quantityAcquired: 0m,
            quantityRemaining: 0m,
            costBasisBrl: 0m,
            CostBasisStatus.Known,
            accountingPolicyVersion,
            createdAt);

    public decimal AverageUnitCostBrl
    {
        get
        {
            if (QuantityRemaining <= 0m || CostBasisBrl is null or <= 0m)
            {
                return 0m;
            }

            return CostBasisBrl.Value / QuantityRemaining;
        }
    }

    public void ApplyAcquisition(decimal quantity, decimal costBrl, DateTimeOffset acquiredAt)
    {
        if (quantity <= 0m)
        {
            throw new DomainException("AcquisitionQuantityInvalid", "Acquisition quantity must be greater than zero.");
        }

        if (costBrl < 0m)
        {
            throw new DomainException("AcquisitionCostInvalid", "Acquisition cost cannot be negative.");
        }

        QuantityAcquired += quantity;
        QuantityRemaining += quantity;
        CostBasisBrl = (CostBasisBrl ?? 0m) + costBrl;
        CostBasisStatus = CostBasisStatus.Known;
        if (acquiredAt < AcquiredAt)
        {
            AcquiredAt = acquiredAt;
        }
    }

    public decimal AllocateDisposalCost(decimal quantity)
    {
        if (quantity <= 0m)
        {
            throw new DomainException("DisposalQuantityInvalid", "Disposal quantity must be greater than zero.");
        }

        if (quantity > QuantityRemaining)
        {
            throw new DomainException(
                "InsufficientInventory",
                "Disposal quantity exceeds remaining inventory for weighted-average pool.");
        }

        if (QuantityRemaining == 0m)
        {
            throw new DomainException("EmptyInventory", "Cannot allocate disposal from an empty inventory pool.");
        }

        var totalCost = CostBasisBrl ?? 0m;
        var costAllocated = totalCost * (quantity / QuantityRemaining);
        QuantityRemaining -= quantity;
        CostBasisBrl = totalCost - costAllocated;

        if (QuantityRemaining == 0m)
        {
            CostBasisBrl = 0m;
        }

        return costAllocated;
    }
}