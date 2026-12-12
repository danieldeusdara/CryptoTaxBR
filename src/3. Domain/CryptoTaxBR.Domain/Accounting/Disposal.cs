using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Accounting;

public sealed class Disposal : Entity
{
    private Disposal()
    {
    }

    private Disposal(
        Guid id,
        Guid ownerId,
        Guid calculationRunId,
        Guid transactionId,
        Guid assetId,
        decimal quantityDisposed,
        decimal? proceedsBrl,
        ProceedsStatus proceedsStatus,
        DateTimeOffset disposalDate,
        string accountingPolicyVersion,
        DisposalCalculationStatus calculationStatus)
        : base(id)
    {
        OwnerId = ownerId;
        CalculationRunId = calculationRunId;
        TransactionId = transactionId;
        AssetId = assetId;
        QuantityDisposed = quantityDisposed;
        ProceedsBrl = proceedsBrl;
        ProceedsStatus = proceedsStatus;
        DisposalDate = disposalDate;
        AccountingPolicyVersion = accountingPolicyVersion;
        CalculationStatus = calculationStatus;
    }

    public Guid OwnerId { get; private set; }

    public Guid CalculationRunId { get; private set; }

    public Guid TransactionId { get; private set; }

    public Guid AssetId { get; private set; }

    public decimal QuantityDisposed { get; private set; }

    public decimal? ProceedsBrl { get; private set; }

    public ProceedsStatus ProceedsStatus { get; private set; }

    public DateTimeOffset DisposalDate { get; private set; }

    public string AccountingPolicyVersion { get; private set; } = null!;

    public DisposalCalculationStatus CalculationStatus { get; private set; }

    public static Disposal Create(
        Guid id,
        Guid ownerId,
        Guid calculationRunId,
        Guid transactionId,
        Guid assetId,
        decimal quantityDisposed,
        decimal? proceedsBrl,
        ProceedsStatus proceedsStatus,
        DateTimeOffset disposalDate,
        string accountingPolicyVersion,
        DisposalCalculationStatus calculationStatus)
    {
        if (quantityDisposed <= 0m)
        {
            throw new DomainException("DisposalQuantityInvalid", "Disposed quantity must be greater than zero.");
        }

        if (proceedsBrl is < 0m)
        {
            throw new DomainException("ProceedsInvalid", "Proceeds cannot be negative.");
        }

        return new Disposal(
            id,
            Guard.Required(ownerId, "OwnerIdRequired", "Owner id is required."),
            calculationRunId,
            transactionId,
            assetId,
            quantityDisposed,
            proceedsBrl,
            proceedsStatus,
            disposalDate,
            accountingPolicyVersion,
            calculationStatus);
    }
}