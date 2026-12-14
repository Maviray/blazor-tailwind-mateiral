using Maviray.Blazor.Components.Material.Components.Feedback;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

/// <summary>
///     A MaviDialog inside the drawer's body opens above the drawer and closes on its own. Its close is not the
///     drawer's: the drawer doesn't ask CanClose and stays open.
/// </summary>
/// <remarks>
///     In the browser a dialog's cancel and close events don't bubble, and Blazor gives them only to the dialog they
///     were fired on. bUnit bubbles them to the drawer's dialog, so a close event of the inner dialog reaches the drawer
///     here; the drawer's isOpen check, which the browser answers true for the open drawer, keeps it open. Escape in the
///     inner dialog is checked in the browser: bUnit would hand its cancel event to the drawer too.
/// </remarks>
public class DialogInDrawerTests : ComponentTestBase
{
    private const string DIALOG_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDialogJsInterop.js";

    private readonly BunitJSModuleInterop _module;

    private int _asked;
    private int _closed;

    public DialogInDrawerTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _module = JSInterop.SetupModule(DIALOG_MODULE);
    }

    [Fact]
    public async Task DialogInsideTheDrawer_OpensAndCloses_DrawerStaysOpen()
    {
        var cut = await OpenDrawerAndDialog();
        var dialogRef = _module.Invocations["showModal"][1].Arguments[0];
        DrawerIsOpen();

        await cut.InvokeAsync(() => Dialog(cut).Hide());
        // The close() the dialog sent makes the browser fire its close event.
        await cut.Find("dialog#dlg").TriggerEventAsync("onclose", EventArgs.Empty);

        cut.WaitForAssertion(() => _module.Invocations["close"].Should().ContainSingle()
            .Which.Arguments.Should().Equal(dialogRef));
        _asked.Should().Be(0);
        _closed.Should().Be(0);
    }

    [Fact]
    public async Task DialogInsideTheDrawer_ItsCloseEvent_DoesNotCloseTheDrawer()
    {
        var cut = await OpenDrawerAndDialog();
        var drawerRef = DrawerIsOpen();

        // The browser closed the dialog by itself, as Chrome does on a second Escape.
        await cut.Find("dialog#dlg").TriggerEventAsync("onclose", EventArgs.Empty);

        _asked.Should().Be(0, "the dialog's close is not the drawer's");
        _closed.Should().Be(0);
        _module.Invocations["close"].Should().NotContain(call => ((ElementReference)call.Arguments[0]!).Id == drawerRef.Id);
        _module.Invocations["showModal"].Should().HaveCount(2, "the drawer stays open, and isn't shown again");
    }

    private async Task<IRenderedComponent<MaviDrawer>> OpenDrawerAndDialog()
    {
        var cut = Render<MaviDrawer>(p => p
            .Add(x => x.Id, "drw")
            .Add(x => x.Heading, "Settings")
            .Add(x => x.CanClose, () =>
            {
                _asked++;
                return Task.FromResult(true);
            })
            .Add(x => x.OnClosed, () => _closed++)
            .AddChildContent<MaviDialog>(dialog => dialog
                .Add(x => x.Id, "dlg")
                .AddChildContent("<p>Dialog body</p>")));

        await cut.InvokeAsync(() => cut.Instance.Display());
        cut.WaitForAssertion(() => _module.Invocations["showModal"].Should().ContainSingle());
        await cut.InvokeAsync(() => Dialog(cut).Display());
        cut.WaitForAssertion(() => _module.Invocations["showModal"].Should().HaveCount(2));

        return cut;
    }

    // isOpen answers true for the drawer's dialog, which is open, and false for the inner dialog.
    private ElementReference DrawerIsOpen()
    {
        var drawerRef = (ElementReference)_module.Invocations["showModal"][0].Arguments[0]!;
        _module.Setup<bool>("isOpen", call => ((ElementReference)call.Arguments[0]!).Id == drawerRef.Id).SetResult(true);
        _module.Setup<bool>("isOpen", call => ((ElementReference)call.Arguments[0]!).Id != drawerRef.Id).SetResult(false);
        return drawerRef;
    }

    private static MaviDialog Dialog(IRenderedComponent<MaviDrawer> cut) => cut.FindComponent<MaviDialog>().Instance;
}
