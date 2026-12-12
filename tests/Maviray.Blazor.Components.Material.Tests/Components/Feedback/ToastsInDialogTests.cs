using Maviray.Blazor.Components.Material.Components.Feedback;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Toastr = Maviray.Blazor.Components.Material.Components.Feedback.MaviToastr;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

/// <summary>
///     An open dialog sits in the browser's top layer and makes the page around it inert, so the toasts move into the
///     topmost open dialog for as long as it is open. When it closes they go to the next dialog down, then back to their
///     place in the page.
/// </summary>
public class ToastsInDialogTests : ComponentTestBase
{
    private const string DIALOG_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDialogJsInterop.js";

    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(5);

    private readonly List<string> _closed = [];
    private readonly List<MaviToastNotification> _toasts = [new("t1", "Saved", "All good", Duration: Duration, ShowProgress: true)];
    private readonly FakeTimeProvider _time = new();

    public ToastsInDialogTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule(DIALOG_MODULE);
        Services.AddSingleton<TimeProvider>(_time);
    }

    [Fact]
    public void NoDialogOpen_ToastsRenderInPlace()
    {
        var cut = RenderHost("a");

        DialogHoldingTheToasts(cut).Should().BeNull();
    }

    [Fact]
    public async Task DialogOpen_ToastsRenderInsideIt()
    {
        var cut = RenderHost("a");

        await cut.InvokeAsync(() => Dialog(cut, "a").Display());

        DialogHoldingTheToasts(cut).Should().Be("a");
        var dialog = cut.Find("dialog#a");
        dialog.FirstElementChild!.HasAttribute("data-mavi-backdrop").Should().BeTrue("the wrapper stays the first child");
        dialog.LastElementChild!.GetAttribute("role").Should().Be("region", "the toasts come after the wrapper, outside the backdrop");
        cut.Find("dialog#a [data-toast-id='t1']").TextContent.Should().Contain("All good");
    }

    [Fact]
    public async Task DialogCloses_ToastsReturnInPlace()
    {
        var cut = RenderHost("a");
        await cut.InvokeAsync(() => Dialog(cut, "a").Display());
        DialogHoldingTheToasts(cut).Should().Be("a");

        await cut.InvokeAsync(() => Dialog(cut, "a").Hide());

        DialogHoldingTheToasts(cut).Should().BeNull();
    }

    [Fact]
    public async Task TopDialogCloses_ToastsMoveToNextDialog()
    {
        var cut = RenderHost("a", "b");
        await cut.InvokeAsync(() => Dialog(cut, "a").Display());
        await cut.InvokeAsync(() => Dialog(cut, "b").Display());

        DialogHoldingTheToasts(cut).Should().Be("b");

        await cut.InvokeAsync(() => Dialog(cut, "b").Hide());

        DialogHoldingTheToasts(cut).Should().Be("a");
    }

    [Fact]
    public async Task LowerDialogClosesFirst_ToastsStayInTopDialog()
    {
        var cut = RenderHost("a", "b");
        await cut.InvokeAsync(() => Dialog(cut, "a").Display());
        await cut.InvokeAsync(() => Dialog(cut, "b").Display());

        await cut.InvokeAsync(() => Dialog(cut, "a").Hide());

        DialogHoldingTheToasts(cut).Should().Be("b");

        await cut.InvokeAsync(() => Dialog(cut, "b").Hide());

        DialogHoldingTheToasts(cut).Should().BeNull();
    }

    [Fact]
    public async Task DialogDisposed_ToastsReturnInPlace()
    {
        var cut = RenderHost("a");
        await cut.InvokeAsync(() => Dialog(cut, "a").Display());
        DialogHoldingTheToasts(cut).Should().Be("a");

        // The page that held the open dialog goes, and the layout's toastr stays.
        RenderAgain(cut);

        cut.FindAll("dialog").Should().BeEmpty();
        DialogHoldingTheToasts(cut).Should().BeNull();
    }

    [Fact]
    public async Task DialogCloses_WhileToastHovered_TimerRuns()
    {
        var cut = RenderHost("a");
        await cut.InvokeAsync(() => Dialog(cut, "a").Display());
        await cut.Find("dialog#a [data-toast-id='t1']").TriggerEventAsync("onmouseenter", new MouseEventArgs());
        _time.Advance(TimeSpan.FromSeconds(10));
        _closed.Should().BeEmpty("the hovered toast is paused");

        // The toast's elements are re-created in the page, so the mouseleave of the ones in the dialog never comes.
        await cut.InvokeAsync(() => Dialog(cut, "a").Hide());

        cut.Find(".mavi-toast-progress").ClassList.Should().NotContain("[animation-play-state:paused]");

        _time.Advance(Duration);

        WaitForAssertion(() => _closed.Should().Equal("t1"));
        RenderAgain(cut, "a");
        cut.FindAll("[data-toast-id]").Should().BeEmpty();
    }

    // The toastr renders again on every hover, focus and new toast. In the dialog its toasts must be updated in place,
    // not built again, or a focused close button would lose its focus and the live region its announcements. A new
    // MaviIcon gets a new id, so the close icon's id tells whether the toast was built again.
    [Fact]
    public async Task ToastInDialog_IsUpdatedInPlace_WhenTheToastrRendersAgain()
    {
        var cut = RenderHost("a");
        await cut.InvokeAsync(() => Dialog(cut, "a").Display());
        var iconId = cut.Find("dialog#a [data-toast-id='t1'] button svg").Id;

        await cut.Find("dialog#a [data-toast-id='t1']").TriggerEventAsync("onfocusin", new FocusEventArgs());

        cut.Find("dialog#a .mavi-toast-progress").ClassList.Should().Contain("[animation-play-state:paused]");
        cut.Find("dialog#a [data-toast-id='t1'] button svg").Id.Should().Be(iconId);
    }

    [Fact]
    public async Task ToastInDialog_CloseButtonWorks()
    {
        var cut = RenderHost("a");
        await cut.InvokeAsync(() => Dialog(cut, "a").Display());

        await cut.Find("dialog#a button[aria-label='Close notification']").ClickAsync(new MouseEventArgs());

        _closed.Should().Equal("t1");
        cut.FindAll("[data-toast-id]").Should().BeEmpty();
        cut.FindAll("[role=region]").Should().ContainSingle().Which.Closest("dialog")!.Id.Should().Be("a");
    }

    // The id of the dialog that holds the toasts' container, or null when the container is in its place in the page.
    // There is only ever one container.
    private static string? DialogHoldingTheToasts(IRenderedComponent<CascadingValue<string>> cut) =>
        cut.FindAll("[role=region]").Should().ContainSingle().Which.Closest("dialog")?.Id;

    private static MaviDialog Dialog(IRenderedComponent<CascadingValue<string>> cut, string id) =>
        cut.FindComponents<MaviDialog>().Single(dialog => dialog.Instance.Id == id).Instance;

    // The host stands for the app: the layout's toastr, then the page's dialogs. It is a CascadingValue only so that a
    // test can render it again with other content, as bUnit's own fragment container can't be given new content.
    private IRenderedComponent<CascadingValue<string>> RenderHost(params string[] dialogIds) =>
        Render<CascadingValue<string>>(p => p.Add(x => x.Value, "app").AddChildContent(Host(dialogIds)));

    // The parent renders again, as after it removed a closed toast or changed the page.
    private void RenderAgain(IRenderedComponent<CascadingValue<string>> cut, params string[] dialogIds) =>
        cut.Render(p => p.Add(x => x.Value, "app").AddChildContent(Host(dialogIds)));

    // The parent removes a closed toast, as an app does.
    private RenderFragment Host(params string[] dialogIds) => builder =>
    {
        builder.OpenComponent<Toastr>(0);
        builder.AddComponentParameter(1, nameof(Toastr.Notifications), _toasts);
        builder.AddComponentParameter(2, nameof(Toastr.OnClose), EventCallback.Factory.Create<string>(this, id =>
        {
            _closed.Add(id);
            _toasts.RemoveAll(toast => toast.Id == id);
        }));
        builder.CloseComponent();

        foreach (var id in dialogIds)
        {
            builder.OpenComponent<MaviDialog>(3);
            builder.SetKey(id);
            builder.AddComponentParameter(4, nameof(MaviDialog.Id), id);
            builder.AddComponentParameter(5, nameof(MaviDialog.ChildContent), (RenderFragment)(body => body.AddMarkupContent(0, "<p>Body text</p>")));
            builder.CloseComponent();
        }
    };
}
