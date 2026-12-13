using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>
///     A JS module reference that, like the real one, throws <see cref="ObjectDisposedException" /> on every call after
///     it is disposed. bUnit's module keeps answering after disposal, so it can't show a call that comes too late. A
///     call can be held, so it is still running when the test disposes the component, and completed later.
/// </summary>
internal sealed class DisposableJsModule : IJSObjectReference
{
    private readonly Dictionary<string, TaskCompletionSource> _held = [];

    /// <summary>The functions called before disposal, in order.</summary>
    public List<string> Calls { get; } = [];

    /// <summary>The functions called after disposal, each of which threw.</summary>
    public List<string> CallsAfterDispose { get; } = [];

    public bool IsDisposed { get; private set; }

    /// <summary>Holds calls of <paramref name="identifier" /> until the returned action completes them.</summary>
    public Action Hold(string identifier)
    {
        var call = new TaskCompletionSource();
        _held[identifier] = call;
        return () => call.SetResult();
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (IsDisposed)
        {
            CallsAfterDispose.Add(identifier);
            throw new ObjectDisposedException(nameof(DisposableJsModule));
        }

        Calls.Add(identifier);

        return _held.TryGetValue(identifier, out var call)
            ? new ValueTask<TValue>(call.Task.ContinueWith(_ => default(TValue)!, TaskContinuationOptions.ExecuteSynchronously))
            : ValueTask.FromResult(default(TValue)!);
    }

    public ValueTask DisposeAsync()
    {
        IsDisposed = true;
        return ValueTask.CompletedTask;
    }
}
