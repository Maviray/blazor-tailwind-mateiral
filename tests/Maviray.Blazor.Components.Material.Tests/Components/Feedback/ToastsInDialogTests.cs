using Maviray.Blazor.Components.Core.Services;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;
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
    private readonly BunitJSModuleInterop _dialogModule;

    public ToastsInDialogTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _dialogModule = JSInterop.SetupModule(DIALOG_MODULE);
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

    // Until showModal has opened it, the dialog is closed, and toasts in it would be out of sight. On the first open
    // that lasts while the dialog's script loads.
    [Fact]
    public async Task DialogOpens_ToastsStayInPlaceUntilShowModalRan()
    {
        var showModal = _dialogModule.SetupVoid("showModal", _ => true);
        var cut = RenderHost("a");

        await cut.InvokeAsync(() => Dialog(cut, "a").Display());

        DialogHoldingTheToasts(cut).Should().BeNull("the dialog is not open yet");

        await cut.InvokeAsync(() => showModal.SetVoidResult());

        cut.WaitForAssertion(() => DialogHoldingTheToasts(cut).Should().Be("a"));
    }

    [Fact]
    public async Task DialogOpensWithoutItsScript_ToastsMoveInOnceItIsOnScreen()
    {
        _dialogModule.SetupVoid("showModal", _ => true).SetException(new JSException("InvalidStateError"));
        var cut = RenderHost("a");

        await cut.InvokeAsync(() => Dialog(cut, "a").Display());

        cut.WaitForAssertion(() => DialogHoldingTheToasts(cut).Should().Be("a"));
        cut.Find("dialog#a").HasAttribute("open").Should().BeTrue();
    }

    // On Blazor Server each render reaches the browser a round trip after the one before, so every render while the
    // dialog closes must hold the toasts: the dialog keeps its outlet, and leaves the toast layer before it closes.
    [Fact]
    public async Task DialogCloses_EveryRenderShowsTheToasts()
    {
        var layer = Services.GetRequiredService<MaviToastLayer>();
        var topWhenClosing = new List<object?>();
        _dialogModule.SetupVoid("close", _ =>
        {
            topWhenClosing.Add(layer.Top);
            return true;
        }).SetVoidResult();
        var cut = RenderHost("a");
        await cut.InvokeAsync(() => Dialog(cut, "a").Display());
        DialogHoldingTheToasts(cut).Should().Be("a");
        layer.Top.Should().NotBeNull("the components share this layer");
        var toastsPerRender = new List<int>();
        cut.OnMarkupUpdated += (_, _) => toastsPerRender.Add(cut.FindAll("[data-toast-id='t1']").Count);

        await cut.InvokeAsync(() => Dialog(cut, "a").Hide());

        toastsPerRender.Should().NotBeEmpty().And.AllSatisfy(count => count.Should().Be(1));
        DialogHoldingTheToasts(cut).Should().BeNull();
        topWhenClosing.Should().NotBeEmpty().And.AllSatisfy(top => top.Should().BeNull("the toasts left before the close"));
    }

    // A move builds the toasts' elements again, so their progress bars start again from full. Their timers start again
    // with the full Duration too, so a toast doesn't close with its bar part-full.
    [Fact]
    public async Task DialogOpens_ToastTimerStartsAgainWithItsFullDuration()
    {
        var cut = RenderHost("a");
        _time.Advance(TimeSpan.FromSeconds(3));

        await cut.InvokeAsync(() => Dialog(cut, "a").Display());
        _time.Advance(TimeSpan.FromSeconds(3));
        await cut.InvokeAsync(() => { });

        _closed.Should().BeEmpty("the timer started again when the toast moved");

        _time.Advance(TimeSpan.FromSeconds(2));

        WaitForAssertion(() => _closed.Should().Equal("t1"));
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
