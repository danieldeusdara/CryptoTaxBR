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
        ValuationStatus valuationStatus,
        string? notes)
        : base(id)
    {
        TransactionId = transactionId;
        AssetId = assetId;
        Direction = direction;
        Quantity = quantity;
        ValuationStatus = valuationStatus;
        Notes = notes;
    }

    public Guid TransactionId { get; private set; }

    public Guid AssetId { get; private set; }

    public LegDirection Direction { get; private set; }

    public decimal Quantity { get; private set; }

    public ValuationStatus ValuationStatus { get; private set; }

    public string? Notes { get; private set; }

    public static TransactionLeg Create(
        Guid id,
        Guid transactionId,
        Guid assetId,
        LegDirection direction,
        decimal quantity,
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

        return new TransactionLeg(
            id,
            Guard.Required(transactionId, "TransactionIdRequired", "Transaction id is required."),
            Guard.Required(assetId, "AssetIdRequired", "Asset id is required."),
            direction,
            quantity,
            valuationStatus,
            Guard.Optional(notes));
    }
}