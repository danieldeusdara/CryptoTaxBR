using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Transactions;

public sealed class TransactionLeg : Entity
{
    private TransactionLeg()
    {
    }

    private TransactionLeg(
        Guid id,
        Guid transactionId,
        Guid assetId,
        LegDirection direction,
        decimal quantity,
        decimal? valueBrl,
        ValuationStatus valuationStatus,
        string? notes)
        : base(id)
    {
        TransactionId = transactionId;
        AssetId = assetId;
        Direction = direction;
        Quantity = quantity;
        ValueBrl = valueBrl;
        ValuationStatus = valuationStatus;
        Notes = notes;
    }

    public Guid TransactionId { get; private set; }

    public Guid AssetId { get; private set; }

    public LegDirection Direction { get; private set; }

    public decimal Quantity { get; private set; }

    /// <summary>Fair value or tax proceeds/cost in BRL for this leg when known.</summary>
    public decimal? ValueBrl { get; private set; }

    public ValuationStatus ValuationStatus { get; private set; }

    public string? Notes { get; private set; }

    public static TransactionLeg Create(
        Guid id,
        Guid transactionId,
        Guid assetId,
        LegDirection direction,
        decimal quantity,
        decimal? valueBrl = null,
        ValuationStatus valuationStatus = ValuationStatus.Unknown,
        string? notes = null)
    {
        if (!Enum.IsDefined(direction))
        {
            throw new DomainException("LegDirectionInvalid", "Leg direction is invalid.");
        }

        if (!Enum.IsDefined(valuationStatus))
        {
            throw new DomainException("ValuationStatusInvalid", "Valuation status is invalid.");
        }

        if (quantity <= 0)
        {
            throw new DomainException("LegQuantityInvalid", "Leg quantity must be greater than zero.");
        }

        if (valueBrl is < 0)
        {
            throw new DomainException("LegValueBrlInvalid", "Leg value in BRL cannot be negative.");
        }

        return new TransactionLeg(
            id,
            Guard.Required(transactionId, "TransactionIdRequired", "Transaction id is required."),
            Guard.Required(assetId, "AssetIdRequired", "Asset id is required."),
            direction,
            quantity,
            valueBrl,
            valuationStatus,
            Guard.Optional(notes));
    }

    public void SetManualValueBrl(decimal valueBrl)
    {
        if (valueBrl <= 0m)
        {
            throw new DomainException("LegValueBrlInvalid", "Leg value in BRL must be greater than zero.");
        }

        ValueBrl = valueBrl;
        ValuationStatus = ValuationStatus.Manual;
    }
}