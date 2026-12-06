namespace CryptoTaxBR.Application.Features.Owners;

public sealed record OwnerProfileResponse(
    Guid Id,
    string DisplayName,
    string CountryCode,
    string? TaxResidence,
    string ReportingCurrency,
    string ReportingTimezone,
    DateTimeOffset CreatedAt);

public sealed record CreateOwnerProfileCommand(
    string DisplayName,
    string CountryCode,
    string? TaxResidence);

public sealed record GetOwnerProfileQuery(Guid Id);

public sealed record ListOwnerProfilesQuery;
