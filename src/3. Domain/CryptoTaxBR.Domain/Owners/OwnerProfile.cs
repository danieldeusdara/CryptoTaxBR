using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Owners;

public sealed class OwnerProfile : Entity
{
    public const string DefaultReportingCurrency = "BRL";

    public const string DefaultReportingTimezone = "America/Sao_Paulo";

    private OwnerProfile()
    {
    }

    private OwnerProfile(
        Guid id,
        string displayName,
        string countryCode,
        string? taxResidence,
        DateTimeOffset createdAt)
        : base(id)
    {
        DisplayName = displayName;
        CountryCode = countryCode;
        TaxResidence = taxResidence;
        ReportingCurrency = DefaultReportingCurrency;
        ReportingTimezone = DefaultReportingTimezone;
        CreatedAt = createdAt;
    }

    public string DisplayName { get; private set; } = null!;

    public string CountryCode { get; private set; } = null!;

    public string? TaxResidence { get; private set; }

    public string ReportingCurrency { get; private set; } = DefaultReportingCurrency;

    public string ReportingTimezone { get; private set; } = DefaultReportingTimezone;

    public DateTimeOffset CreatedAt { get; private set; }

    public static OwnerProfile Create(
        Guid id,
        string displayName,
        string countryCode,
        string? taxResidence,
        DateTimeOffset createdAt)
    {
        var code = Guard.Required(countryCode, "CountryCodeRequired", "Country code is required.")
            .ToUpperInvariant();
        if (code.Length != 2 || !code.All(char.IsLetter))
        {
            throw new DomainException("CountryCodeInvalid", "Country code must be a two-letter ISO code.");
        }

        return new OwnerProfile(
            id,
            Guard.Required(displayName, "DisplayNameRequired", "Display name is required."),
            code,
            Guard.Optional(taxResidence),
            Guard.Required(createdAt, "TimestampRequired", "Timestamp is required."));
    }
}
