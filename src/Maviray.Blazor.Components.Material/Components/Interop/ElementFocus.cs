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
    /// <param name="element">The element to focus.</param>
    /// <param name="preventScroll">
    ///     Whether the browser leaves the element where it is, instead of scrolling it and its containers into view.
    /// </param>
    public static async Task TryFocusAsync(ElementReference element, bool preventScroll = false)
    {
        if (element.Context is null)
            return;

        try
        {
            await element.FocusAsync(preventScroll);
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
