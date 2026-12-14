using Maviray.Blazor.Components.Material.Components.Feedback;

namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>
///     An app's own MaviDialog that overrides OnInitialized without calling base, as Blazor code often does because
///     ComponentBase's OnInitialized is empty.
/// </summary>
public sealed class DialogSkippingBaseInitialization : MaviDialog
{
    protected override void OnInitialized()
    {
    }
}
