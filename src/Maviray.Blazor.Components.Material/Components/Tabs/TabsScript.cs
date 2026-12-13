using Maviray.Blazor.Components.Material.Components.Interop;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Tabs;

/// <summary>
///     The small script of a tab list: it cancels the browser default of the keys the tab list handles, so they don't
///     scroll the page or a scrolling container. It loads and fails like every <see cref="ScriptModule" />: a failure
///     is passed to <paramref name="onFailure" /> and never escapes, and a failed import is not kept.
/// </summary>
internal sealed class TabsScript(IJSRuntime jsRuntime, Action<JSException> onFailure)
    : ScriptModule(jsRuntime, MODULE_PATH, onFailure)
{
    private const string MODULE_PATH = "./_content/Maviray.Blazor.Components.Material/js/maviTabsJsInterop.js";
}
