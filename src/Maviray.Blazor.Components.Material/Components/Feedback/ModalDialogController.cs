using Maviray.Blazor.Components.Core.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Feedback;

/// <summary>
///     Keeps a native &lt;dialog&gt; in step with the component that renders it, for <see cref="MaviDialog" /> and
///     <c>MaviDrawer</c>. The component decides whether it is visible, and after every render the controller
///     makes the page follow: showModal when it became visible, close when it was hidden. When the script fails, the
///     dialog renders with the open attribute until it is hidden. The controller also tells the component when the
///     browser closed the dialog by itself, and puts the dialog's toast section on the <see cref="MaviToastLayer" />
///     while the dialog is on screen. What a close means stays with the component.
/// </summary>
internal sealed class ModalDialogController(
    IJSRuntime jsRuntime,
    MaviToastLayer toastLayer,
    Func<bool> isVisible,
    Func<ElementReference> dialog,
    Action requestRender,
    Action<JSException> onScriptFailure) : IAsyncDisposable
{
    private DialogScript? _script;

    // showModal opened the dialog, and the component hasn't closed it since.
    private bool _shownModal;

    // The script failed, so the dialog renders with the open attribute until it is hidden.
    private bool _openWithoutScript;

    private bool _syncing;
    private bool _disposed;

    // The toast section is on the toast layer's stack.
    private bool _toastSectionPushed;

    /// <summary>
    ///     The id of this dialog's toast section, for the component's &lt;SectionOutlet&gt;. Two outlets with one id
    ///     throw, so each dialog has its own.
    /// </summary>
    public object ToastSection { get; } = new();

    /// <summary>
    ///     The component is visible and showModal failed: the dialog renders with the open attribute.
    /// </summary>
    public bool OpenWithoutScript => isVisible() && _openWithoutScript;

    private DialogScript Script => _script ??= new(jsRuntime, onScriptFailure);

    /// <summary>
    ///     Makes the page follow the component's visible state. Call it at the end of every OnAfterRenderAsync.
    /// </summary>
    public async Task SyncAsync()
    {
        await SyncOpenStateAsync();

        // Also after the render that opened the dialog without its script, and the one that hid it again.
        SyncToastLayer();
    }

    // The toasts move into a dialog only once it is on screen: showModal opened it, or it rendered open without its
    // script. Before that it is closed, and on its first open the script is still loading. A dialog that is no longer
    // on screen leaves the toast layer's stack wherever it is in it, and the toasts move on to the new top.
    private void SyncToastLayer()
    {
        if (_disposed)
            return;

        var onScreen = isVisible() && (_shownModal || _openWithoutScript);

        if (onScreen && !_toastSectionPushed)
        {
            _toastSectionPushed = true;
            toastLayer.Push(ToastSection);
        }
        else if (!onScreen && _toastSectionPushed)
        {
            _toastSectionPushed = false;
            toastLayer.Remove(ToastSection);
        }
    }

    // The component's state decides whether the dialog is open, and after every render the script makes the page follow
    // it: showModal when the dialog became visible, close when it was hidden after showModal ran. A dialog shown and
    // hidden again before it rendered calls neither. One sync runs at a time and reads the state again after each await,
    // so a render meanwhile, such as a Hide while showModal is on its way, is caught up with. On Blazor Server the
    // component can be disposed during any await, and nothing reaches the module after that.
    private async Task SyncOpenStateAsync()
    {
        if (_syncing)
            return;

        _syncing = true;

        try
        {
            while (!_disposed)
            {
                var visible = isVisible();

                if (!visible)
                {
                    // Hidden: the next display tries the script again.
                    _openWithoutScript = false;
                }

                if (visible && !_shownModal && !_openWithoutScript)
                {
                    var shown = await Script.TryRunAsync(module =>
                        _disposed ? ValueTask.CompletedTask : module.InvokeVoidAsync("showModal", dialog()));

                    if (shown)
                    {
                        _shownModal = true;
                        SyncToastLayer();
                    }
                    else if (!_disposed)
                    {
                        // On screen and usable, though not modal.
                        _openWithoutScript = true;
                        requestRender();
                    }
                }
                else if (!visible && _shownModal)
                {
                    _shownModal = false;

                    // The toasts leave first, so the toastr's render that moves them back to the page reaches the
                    // browser before the close does.
                    SyncToastLayer();
                    await Script.TryRunAsync(module =>
                        _disposed ? ValueTask.CompletedTask : module.InvokeVoidAsync("close", dialog()));
                }
                else
                {
                    return;
                }
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    /// <summary>
    ///     Call it from the dialog's close event. Returns true when the browser closed a visible dialog by itself, as
    ///     Chrome does on a second Escape after a cancelled one, or as a form with method="dialog" does. The dialog's
    ///     own close, after the component hid it, returns false, and so does the close event of an earlier close that
    ///     arrives after showModal opened the dialog again. When it returns true, the dialog is off screen and its
    ///     toasts have gone back; the component decides what the close means. A component that stays visible gets
    ///     showModal again after its next render.
    /// </summary>
    public async Task<bool> BrowserClosedAsync()
    {
        if (_disposed || !isVisible() || !(_shownModal || _openWithoutScript))
            return false;

        if (_shownModal)
        {
            // The close event of a close the dialog made itself can arrive after showModal opened it again, as it
            // can on WebAssembly. The dialog is then still open.
            var stillOpen = false;

            await Script.TryRunAsync(async module =>
            {
                if (!_disposed)
                {
                    stillOpen = await module.InvokeAsync<bool>("isOpen", dialog());
                }
            });

            if (stillOpen || _disposed || !isVisible())
                return false;
        }

        _shownModal = false;
        _openWithoutScript = false;

        // The browser has closed it, so the toasts go back to the page now.
        SyncToastLayer();

        return true;
    }

    /// <summary>
    ///     Removes the toast section, closes a dialog that showModal opened, and releases the script. Nothing escapes.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        // The toasts go back to the dialog below, or to the page.
        _toastSectionPushed = false;
        toastLayer.Remove(ToastSection);

        if (_script is not null)
        {
            await _script.DisposeAsync(async module =>
            {
                if (_shownModal)
                {
                    _shownModal = false;
                    await module.InvokeVoidAsync("close", dialog());
                }
            });
        }
    }
}
