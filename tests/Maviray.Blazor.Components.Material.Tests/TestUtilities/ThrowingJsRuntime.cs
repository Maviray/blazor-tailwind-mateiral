using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>
///     A JS runtime whose calls all fail with <paramref name="failure" />: a <see cref="TaskCanceledException" /> as when
///     a Blazor Server call times out while the client is away, or an <see cref="ObjectDisposedException" /> as when the
///     runtime or a module went with its circuit. A cancellation ends the call's task canceled, as the real timeout
///     does. Imports succeed, unless <see cref="FailsImports" /> is set, and return a module whose calls, and its
///     disposal, fail the same way.
/// </summary>
internal sealed class ThrowingJsRuntime(Exception failure) : IJSRuntime
{
    /// <summary>Whether imports fail too.</summary>
    public bool FailsImports { get; init; }

    /// <summary>The functions called on the runtime and on its modules, in order. Successful imports are not listed.</summary>
    public List<string> Calls { get; } = [];

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (identifier == "import" && !FailsImports)
        {
            return ValueTask.FromResult((TValue)(object)new FailingModule(this));
        }

        Calls.Add(identifier);
        return Fail<TValue>();
    }

    private ValueTask<TValue> Fail<TValue>() =>
        failure is OperationCanceledException
            ? ValueTask.FromCanceled<TValue>(new CancellationToken(canceled: true))
            : ValueTask.FromException<TValue>(failure);

    private sealed class FailingModule(ThrowingJsRuntime runtime) : IJSObjectReference
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            runtime.Calls.Add(identifier);
            return runtime.Fail<TValue>();
        }

        public ValueTask DisposeAsync()
        {
            runtime.Calls.Add("dispose module");
            return new ValueTask(runtime.Fail<object>().AsTask());
        }
    }
}
