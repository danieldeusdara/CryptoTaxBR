namespace CryptoTaxBR.Domain.Common;

internal static class Guard
{
    public static string Required(string? value, string code, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(code, message);
        }

        return value.Trim();
    }

    public static Guid Required(Guid value, string code, string message)
    {
        if (value == Guid.Empty)
        {
            throw new DomainException(code, message);
        }

        return value;
    }

    public static DateTimeOffset Required(DateTimeOffset value, string code, string message)
    {
        if (value == default)
        {
            throw new DomainException(code, message);
        }

        return value;
    }

    public static string? Optional(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }
}
