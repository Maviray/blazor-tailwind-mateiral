using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>
///     A JS runtime whose module imports all return <paramref name="module" />. Every other call is noted and does
///     nothing.
/// </summary>
internal sealed class ModuleJsRuntime(IJSObjectReference module) : IJSRuntime
{
    /// <summary>The functions called, other than imports, in order.</summary>
    public List<string> Calls { get; } = [];

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (identifier == "import")
        {
            return ValueTask.FromResult((TValue)module);
        }

        Calls.Add(identifier);
        return ValueTask.FromResult(default(TValue)!);
    }
}
