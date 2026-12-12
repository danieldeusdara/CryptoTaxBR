using CryptoTaxBR.Domain.Accounting;

namespace CryptoTaxBR.Domain.Tests.Accounting;

public sealed class AcquisitionLotTests
{
    [Fact]
    public void Weighted_average_acquisition_and_disposal()
    {
        var lot = AcquisitionLot.OpenPool(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            AccountingPolicyVersions.WeightedAverageV1,
            DateTimeOffset.UtcNow);

        lot.ApplyAcquisition(2m, 200m, DateTimeOffset.UtcNow);
        lot.ApplyAcquisition(2m, 400m, DateTimeOffset.UtcNow);

        Assert.Equal(4m, lot.QuantityRemaining);
        Assert.Equal(600m, lot.CostBasisBrl);

        var cost = lot.AllocateDisposalCost(1m);
        Assert.Equal(150m, cost);
        Assert.Equal(3m, lot.QuantityRemaining);
        Assert.Equal(450m, lot.CostBasisBrl);
    }

    [Fact]
    public void Disposal_cannot_exceed_inventory()
    {
        var lot = AcquisitionLot.OpenPool(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            AccountingPolicyVersions.WeightedAverageV1,
            DateTimeOffset.UtcNow);

        lot.ApplyAcquisition(1m, 100m, DateTimeOffset.UtcNow);

        Assert.Throws<Domain.Common.DomainException>(() => lot.AllocateDisposalCost(2m));
    }
}