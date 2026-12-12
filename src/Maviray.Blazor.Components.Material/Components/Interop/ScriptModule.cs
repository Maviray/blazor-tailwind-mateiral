using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Interop;

/// <summary>
///     A small JavaScript module that a component imports on first use. The script only improves the component, so a
///     script failure is passed to <paramref name="onFailure" /> and never escapes, and a disconnected circuit or a
///     module already disposed is ignored. A failed import is not kept, so the next use imports again.
/// </summary>
internal class ScriptModule(IJSRuntime jsRuntime, string path, Action<JSException> onFailure)
{
    private Task<IJSObjectReference>? _module;

    /// <summary>The module, imported on first use. A failed import is dropped and thrown.</summary>
    public async Task<IJSObjectReference> GetModuleAsync()
    {
        _module ??= jsRuntime.InvokeAsync<IJSObjectReference>("import", path).AsTask();

        try
        {
            return await _module;
        }
        catch
        {
            _module = null;
            throw;
        }
    }

    /// <summary>
    ///     Runs <paramref name="action" /> on the module. Returns false when the script failed, after reporting it,
    ///     and when the circuit or the module is gone.
    /// </summary>
    public async Task<bool> TryRunAsync(Func<IJSObjectReference, ValueTask> action)
    {
        try
        {
            await action(await GetModuleAsync());
            return true;
        }
        catch (JSDisconnectedException)
        {
            return false;
        }
        catch (ObjectDisposedException)
        {
            // The module was disposed while this call was on its way, so there is nothing left to run it on.
            return false;
        }
        catch (JSException ex)
        {
            onFailure(ex);
            return false;
        }
    }

    /// <summary>
    ///     When the module was loaded, runs <paramref name="cleanup" /> on it and then releases it. A failing
    ///     cleanup is reported; a disconnected circuit is ignored, because the browser has already discarded the
    ///     listeners, and so is a module that was already disposed.
    /// </summary>
    public async ValueTask DisposeAsync(Func<IJSObjectReference, ValueTask> cleanup)
    {
        if (_module is not { IsCompletedSuccessfully: true })
            return;

        try
        {
            var module = await _module;

            try
            {
                await cleanup(module);
            }
            finally
            {
                await module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
            // The circuit is gone, so the browser has already discarded the listeners.
        }
        catch (ObjectDisposedException)
        {
            // The module was disposed already, by an earlier cleanup.
        }
        catch (JSException ex)
        {
            onFailure(ex);
        }
    }
}
