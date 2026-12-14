using Maviray.Blazor.Components.Material.Components.Feedback;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Toastr = Maviray.Blazor.Components.Material.Components.Feedback.MaviToastr;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

/// <summary>
///     An open drawer is in the browser's top layer, as an open dialog is, so the toasts move into it while it is the
///     topmost open overlay. A dialog opened from inside the drawer takes them while it is open, and gives them back.
/// </summary>
public class ToastsInDrawerTests : ComponentTestBase
{
    private const string DIALOG_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDialogJsInterop.js";

    private readonly List<MaviToastNotification> _toasts = [new("t1", "Saved", "All good", Duration: TimeSpan.FromSeconds(5))];

    public ToastsInDrawerTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule(DIALOG_MODULE);
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
    }

    [Fact]
    public async Task DrawerOpen_ToastsRenderInsideIt()
    {
        var cut = RenderHost();

        await cut.InvokeAsync(() => Drawer(cut).Display());

        DialogHoldingTheToasts(cut).Should().Be("drw");
        var drawer = cut.Find("dialog#drw");
        drawer.FirstElementChild!.HasAttribute("data-mavi-backdrop").Should().BeTrue("the wrapper stays the first child");
        drawer.LastElementChild!.GetAttribute("role").Should().Be("region", "the toasts come after the wrapper, outside the backdrop");
    }

    [Fact]
    public async Task DrawerCloses_ToastsReturnInPlace()
    {
        var cut = RenderHost();
        await cut.InvokeAsync(() => Drawer(cut).Display());
        DialogHoldingTheToasts(cut).Should().Be("drw");

        await cut.InvokeAsync(() => Drawer(cut).Hide());

        DialogHoldingTheToasts(cut).Should().BeNull();
    }

    [Fact]
    public async Task DialogOpenedOverTheDrawer_TakesTheToasts_AndGivesThemBack()
    {
        var cut = RenderHost();
        await cut.InvokeAsync(() => Drawer(cut).Display());

        await cut.InvokeAsync(() => Dialog(cut).Display());

        DialogHoldingTheToasts(cut).Should().Be("dlg");

        await cut.InvokeAsync(() => Dialog(cut).Hide());

        DialogHoldingTheToasts(cut).Should().Be("drw");
    }

    // The id of the dialog that holds the toasts' container, or null when the container is in its place in the page.
    private static string? DialogHoldingTheToasts(IRenderedComponent<CascadingValue<string>> cut) =>
        cut.FindAll("[role=region]").Should().ContainSingle().Which.Closest("dialog")?.Id;

    private static MaviDrawer Drawer(IRenderedComponent<CascadingValue<string>> cut) =>
        cut.FindComponent<MaviDrawer>().Instance;

    private static MaviDialog Dialog(IRenderedComponent<CascadingValue<string>> cut) =>
        cut.FindComponent<MaviDialog>().Instance;

    // The host stands for the app: the layout's toastr, then the page's drawer, with a dialog in its body.
    private IRenderedComponent<CascadingValue<string>> RenderHost() =>
        Render<CascadingValue<string>>(p => p.Add(x => x.Value, "app").AddChildContent(builder =>
        {
            builder.OpenComponent<Toastr>(0);
            builder.AddComponentParameter(1, nameof(Toastr.Notifications), _toasts);
            builder.CloseComponent();

            builder.OpenComponent<MaviDrawer>(2);
            builder.AddComponentParameter(3, nameof(MaviDrawer.Id), "drw");
            builder.AddComponentParameter(4, nameof(MaviDrawer.Heading), "Settings");
            builder.AddComponentParameter(5, nameof(MaviDrawer.ChildContent), (RenderFragment)(body =>
            {
                body.OpenComponent<MaviDialog>(0);
                body.AddComponentParameter(1, nameof(MaviDialog.Id), "dlg");
                body.AddComponentParameter(2, nameof(MaviDialog.ChildContent), (RenderFragment)(dialog => dialog.AddMarkupContent(0, "<p>Dialog body</p>")));
                body.CloseComponent();
            }));
            builder.CloseComponent();
        }));
}
