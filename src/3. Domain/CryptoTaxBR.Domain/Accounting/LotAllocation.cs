using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Accounting;

public sealed class LotAllocation : Entity
{
    private LotAllocation()
    {
    }

    private LotAllocation(
        Guid id,
        Guid disposalId,
        Guid acquisitionLotId,
        decimal quantityAllocated,
        decimal costAllocatedBrl,
        AllocationMethod allocationMethod,
        DateTimeOffset createdAt)
        : base(id)
    {
        DisposalId = disposalId;
        AcquisitionLotId = acquisitionLotId;
        QuantityAllocated = quantityAllocated;
        CostAllocatedBrl = costAllocatedBrl;
        AllocationMethod = allocationMethod;
        CreatedAt = createdAt;
    }

    public Guid DisposalId { get; private set; }

    public Guid AcquisitionLotId { get; private set; }

    public decimal QuantityAllocated { get; private set; }

    public decimal CostAllocatedBrl { get; private set; }

    public AllocationMethod AllocationMethod { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static LotAllocation Create(
        Guid id,
        Guid disposalId,
        Guid acquisitionLotId,
        decimal quantityAllocated,
        decimal costAllocatedBrl,
        AllocationMethod allocationMethod,
        DateTimeOffset createdAt)
    {
        if (quantityAllocated <= 0m)
        {
            throw new DomainException("AllocationQuantityInvalid", "Allocated quantity must be greater than zero.");
        }

        if (costAllocatedBrl < 0m)
        {
            throw new DomainException("AllocationCostInvalid", "Allocated cost cannot be negative.");
        }

        if (!Enum.IsDefined(allocationMethod))
        {
            throw new DomainException("AllocationMethodInvalid", "Allocation method is invalid.");
        }

        return new LotAllocation(
            id,
            Guard.Required(disposalId, "DisposalIdRequired", "Disposal id is required."),
            acquisitionLotId,
            quantityAllocated,
            costAllocatedBrl,
            allocationMethod,
            createdAt);
    }
}