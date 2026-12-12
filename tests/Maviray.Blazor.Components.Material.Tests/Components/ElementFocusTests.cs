using Maviray.Blazor.Components.Material.Components.Interop;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components;

/// <summary>
///     Focus moves from OnAfterRenderAsync and event handlers. An element that left the page, a circuit that is gone,
///     and a Blazor Server call that timed out while the client was away leave nothing to focus, so none of them
///     escapes.
/// </summary>
public class ElementFocusTests
{
    public static TheoryData<Exception> Failures => new()
    {
        new JSException("the element left the page"),
        new JSDisconnectedException("the circuit is gone"),
        new TaskCanceledException("the call timed out while the client was away")
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task FailedFocus_IsNotThrown(Exception failure)
    {
        var runtime = new ThrowingJsRuntime(failure);
        var element = new ElementReference("element", new WebElementReferenceContext(runtime));

        var focus = async () => await ElementFocus.TryFocusAsync(element);

        await focus.Should().NotThrowAsync();
        runtime.Calls.Should().ContainSingle("the focus was tried");
    }
}
