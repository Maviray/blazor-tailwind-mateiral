using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>
///     A JS runtime whose module imports fail, as when a script is missing or blocked by a content security
///     policy. Every other call does nothing.
/// </summary>
public sealed class ImportFailingJsRuntime : IJSRuntime
{
    /// <summary>How many imports were attempted.</summary>
    public int ImportAttempts { get; private set; }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (identifier != "import")
        {
            return ValueTask.FromResult(default(TValue)!);
        }

        ImportAttempts++;
        return ValueTask.FromException<TValue>(new JSException("Failed to fetch dynamically imported module"));
    }
}
