using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Accounting;

public sealed class AccountingCalculationRun : Entity
{
    private AccountingCalculationRun()
    {
    }

    private AccountingCalculationRun(
        Guid id,
        Guid ownerId,
        string policyVersion,
        DateTimeOffset? periodStart,
        DateTimeOffset? periodEnd,
        DateTimeOffset calculatedAt)
        : base(id)
    {
        OwnerId = ownerId;
        PolicyVersion = policyVersion;
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
        CalculatedAt = calculatedAt;
        Status = DisposalCalculationStatus.Complete;
    }

    public Guid OwnerId { get; private set; }

    public string PolicyVersion { get; private set; } = null!;

    public DateTimeOffset? PeriodStart { get; private set; }

    public DateTimeOffset? PeriodEnd { get; private set; }

    public DateTimeOffset CalculatedAt { get; private set; }

    public DisposalCalculationStatus Status { get; private set; }

    public int DisposalCount { get; private set; }

    public decimal TotalRealizedResultBrl { get; private set; }

    public static AccountingCalculationRun Create(
        Guid id,
        Guid ownerId,
        string policyVersion,
        DateTimeOffset? periodStart,
        DateTimeOffset? periodEnd,
        DateTimeOffset calculatedAt)
    {
        if (string.IsNullOrWhiteSpace(policyVersion))
        {
            throw new DomainException("PolicyVersionRequired", "Accounting policy version is required.");
        }

        return new AccountingCalculationRun(
            id,
            Guard.Required(ownerId, "OwnerIdRequired", "Owner id is required."),
            policyVersion.Trim(),
            periodStart,
            periodEnd,
            calculatedAt);
    }

    public void SetSummary(int disposalCount, decimal totalRealizedResultBrl, DisposalCalculationStatus status)
    {
        if (disposalCount < 0)
        {
            throw new DomainException("DisposalCountInvalid", "Disposal count cannot be negative.");
        }

        DisposalCount = disposalCount;
        TotalRealizedResultBrl = totalRealizedResultBrl;
        Status = status;
    }
}