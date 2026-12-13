using Maviray.Blazor.Components.Material.Components.Interop;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Feedback;

/// <summary>
///     The small script of a dialog: it opens the native &lt;dialog&gt; with showModal(), closes it, and tells whether it
///     is open. It loads and fails like every <see cref="ScriptModule" />: a failure is passed to
///     <paramref name="onFailure" /> and never escapes, and a failed import is not kept.
/// </summary>
internal sealed class DialogScript(IJSRuntime jsRuntime, Action<JSException> onFailure)
    : ScriptModule(jsRuntime, MODULE_PATH, onFailure)
{
    private const string MODULE_PATH = "./_content/Maviray.Blazor.Components.Material/js/maviDialogJsInterop.js";
}
