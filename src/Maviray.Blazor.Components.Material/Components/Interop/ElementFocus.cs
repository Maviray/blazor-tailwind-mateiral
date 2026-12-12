using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Interop;

/// <summary>
///     Moves focus to an element a component rendered. An element that was never rendered, or left the page before
///     the call reached the browser, can't take focus, and neither can a page whose circuit is gone or whose call timed
///     out; that is not an error, so it never escapes into the render.
/// </summary>
internal static class ElementFocus
{
    public static async Task TryFocusAsync(ElementReference element)
    {
        if (element.Context is null)
            return;

        try
        {
            await element.FocusAsync();
        }
        catch (JSDisconnectedException)
        {
            // The circuit is gone, so there is no page to focus.
        }
        catch (OperationCanceledException)
        {
            // The call timed out while the client was away (Blazor Server).
        }
        catch (JSException)
        {
            // The element left the page before it could take focus.
        }
    }
}
