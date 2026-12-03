using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Application.Common;

public sealed record ApplicationError(string Code, string Message);

public sealed class Result<T>
{
    private Result(T? value, ApplicationError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public ApplicationError? Error { get; }

    public bool IsSuccess => Error is null;

    public static Result<T> Success(T value) => new(value, null);

    public static Result<T> Failure(string code, string message) =>
        new(default, new ApplicationError(code, message));

    public static async Task<Result<T>> CatchDomainAsync(Func<Task<Result<T>>> action)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (DomainException exception)
        {
            return Failure(exception.Code, exception.Message);
        }
    }
}
