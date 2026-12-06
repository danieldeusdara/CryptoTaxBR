using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Owners;

namespace CryptoTaxBR.Application.Features.Owners;

internal static class OwnerProfileMapper
{
    public static OwnerProfileResponse ToResponse(OwnerProfile owner) =>
        new(
            owner.Id,
            owner.DisplayName,
            owner.CountryCode,
            owner.TaxResidence,
            owner.ReportingCurrency,
            owner.ReportingTimezone,
            owner.CreatedAt);
}

public sealed class CreateOwnerProfileHandler(
    IOwnerProfileRepository owners,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public Task<Result<OwnerProfileResponse>> HandleAsync(
        CreateOwnerProfileCommand command,
        CancellationToken cancellationToken) =>
        Result<OwnerProfileResponse>.CatchDomainAsync(() => CreateAsync(command, cancellationToken));

    private async Task<Result<OwnerProfileResponse>> CreateAsync(
        CreateOwnerProfileCommand command,
        CancellationToken cancellationToken)
    {
        var owner = OwnerProfile.Create(
            Guid.NewGuid(),
            command.DisplayName,
            command.CountryCode,
            command.TaxResidence,
            timeProvider.GetUtcNow());

        await owners.AddAsync(owner, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<OwnerProfileResponse>.Success(OwnerProfileMapper.ToResponse(owner));
    }
}

public sealed class ListOwnerProfilesHandler(IOwnerProfileRepository owners)
{
    public async Task<Result<IReadOnlyList<OwnerProfileResponse>>> HandleAsync(
        ListOwnerProfilesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var items = await owners.ListAsync(cancellationToken);
        return Result<IReadOnlyList<OwnerProfileResponse>>.Success(
            items.Select(OwnerProfileMapper.ToResponse).ToList());
    }
}

public sealed class GetOwnerProfileHandler(IOwnerProfileRepository owners)
{
    public async Task<Result<OwnerProfileResponse>> HandleAsync(
        GetOwnerProfileQuery query,
        CancellationToken cancellationToken)
    {
        var owner = await owners.GetByIdAsync(query.Id, cancellationToken);
        if (owner is null)
        {
            return Result<OwnerProfileResponse>.Failure("OwnerNotFound", "Owner profile was not found.");
        }

        return Result<OwnerProfileResponse>.Success(OwnerProfileMapper.ToResponse(owner));
    }
}
