using Microsoft.JSInterop;

namespace CryptoTaxBR.IntegrationTests.Web;

/// <summary>
/// Blazor Server integration tests do not provide a browser; storage calls are no-ops.
/// </summary>
internal sealed class StubJsRuntime : IJSRuntime
{
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        default(TValue) is null
            ? ValueTask.FromResult<TValue>(default!)
            : ValueTask.FromResult(default(TValue)!);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
        InvokeAsync<TValue>(identifier, args);
}