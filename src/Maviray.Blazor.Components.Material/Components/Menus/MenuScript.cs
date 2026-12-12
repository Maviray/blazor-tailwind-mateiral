using Maviray.Blazor.Components.Material.Components.Interop;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Menus;

/// <summary>
///     The small script of a menu button: it places the open menu from its button, where a scrolling container can't
///     clip it, and cancels the browser default of the keys the menu handles, so they don't scroll the page or close an
///     enclosing dialog. It loads and fails like every <see cref="ScriptModule" />: a failure is passed to
///     <paramref name="onFailure" /> and never escapes, and a failed import is not kept.
/// </summary>
internal sealed class MenuScript(IJSRuntime jsRuntime, Action<JSException> onFailure)
    : ScriptModule(jsRuntime, MODULE_PATH, onFailure)
{
    private const string MODULE_PATH = "./_content/Maviray.Blazor.Components.Material/js/maviMenuJsInterop.js";
}
