using Maviray.Blazor.Components.Material.Components.Interop;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     The small script of the date input and its calendar: it closes the calendar on a click outside the field, and
///     cancels the browser default of the keys the calendar's day grid handles. It loads and fails like every
///     <see cref="ScriptModule" />: a failure is passed to <paramref name="onFailure" /> and never escapes, and a
///     failed import is not kept.
/// </summary>
internal sealed class DatePickerScript(IJSRuntime jsRuntime, Action<JSException> onFailure)
    : ScriptModule(jsRuntime, MODULE_PATH, onFailure)
{
    private const string MODULE_PATH = "./_content/Maviray.Blazor.Components.Material/js/maviDatePickerJsInterop.js";
}
