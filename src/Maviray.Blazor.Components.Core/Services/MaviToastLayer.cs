namespace Maviray.Blazor.Components.Core.Services;

/// <summary>
///     The open dialogs of one circuit, as a stack of section ids. An open modal dialog sits in the browser's top layer
///     and makes the page around it inert, so the toasts render into the topmost open dialog's section instead of their
///     place in the page. Registered as scoped by <c>AddMaviComponents()</c>. The renderer serialises every call, so it
///     takes no lock.
/// </summary>
public sealed class MaviToastLayer
{
    private readonly List<object> _openDialogs = [];

    /// <summary>
    ///     The section id of the topmost open dialog; null when none is open.
    /// </summary>
    public object? Top => _openDialogs.Count == 0 ? null : _openDialogs[^1];

    /// <summary>
    ///     Raised after a <see cref="Push" /> or <see cref="Remove" /> that changes <see cref="Top" />.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    ///     A dialog opened: its section becomes the top.
    /// </summary>
    public void Push(object sectionId)
    {
        _openDialogs.Add(sectionId);
        Changed?.Invoke();
    }

    /// <summary>
    ///     A dialog closed or was disposed. It leaves the stack wherever it is; only the top's leaving changes
    ///     <see cref="Top" />, to the dialog below it.
    /// </summary>
    public void Remove(object sectionId)
    {
        var index = _openDialogs.LastIndexOf(sectionId);

        if (index < 0)
            return;

        var wasTop = index == _openDialogs.Count - 1;
        _openDialogs.RemoveAt(index);

        if (wasTop)
        {
            Changed?.Invoke();
        }
    }
}
