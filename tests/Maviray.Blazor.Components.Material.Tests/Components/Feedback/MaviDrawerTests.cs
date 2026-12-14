using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

/// <summary>
///     The drawer opens and closes its native &lt;dialog&gt; as MaviDialog does: showModal when it is displayed, close
///     when it is hidden, and the open attribute when its script fails. The ×, Escape and a close the browser made by
///     itself close it, and every close raises OnClosed once.
/// </summary>
public class MaviDrawerTests : ComponentTestBase
{
    private const string DRAWER_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDialogJsInterop.js";

    private int _closed;

    public MaviDrawerTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task Display_CallsShowModal_Once()
    {
        var module = JSInterop.SetupModule(DRAWER_MODULE);
        var cut = RenderDrawer();

        module.Invocations["showModal"].Should().BeEmpty("a hidden drawer isn't opened");

        await cut.InvokeAsync(() => cut.Instance.Display());

        cut.Find("dialog").HasAttribute("open").Should().BeFalse("showModal opens it, as a modal dialog");
        cut.WaitForAssertion(() => module.Invocations["showModal"].Should().ContainSingle()
            .Which.Arguments.Should().ContainSingle().Which.Should().BeOfType<ElementReference>());
        module.Invocations["close"].Should().BeEmpty();

        cut.Render(p => p.Add(x => x.Class, "my-drawer"));

        module.Invocations["showModal"].Should().ContainSingle("a render of an open drawer doesn't open it again");
    }

    [Fact]
    public async Task Hide_CallsClose_AndRaisesOnClosedOnce()
    {
        var module = JSInterop.SetupModule(DRAWER_MODULE);
        var cut = RenderDrawer();
        await cut.InvokeAsync(() => cut.Instance.Display());

        await cut.InvokeAsync(() => cut.Instance.Hide());

        cut.WaitForAssertion(() => module.Invocations["close"].Should().ContainSingle());
        module.Invocations["close"][0].Arguments.Should().Equal(module.Invocations["showModal"][0].Arguments);
        _closed.Should().Be(1);
    }

    [Fact]
    public async Task DisplayOnOpen_AndHideOnClosed_DoNothing()
    {
        var module = JSInterop.SetupModule(DRAWER_MODULE);
        var cut = RenderDrawer();

        await cut.InvokeAsync(() => cut.Instance.Hide());

        _closed.Should().Be(0, "a closed drawer doesn't close again");

        await cut.InvokeAsync(() => cut.Instance.Display());
        await cut.InvokeAsync(() => cut.Instance.Display());

        cut.WaitForAssertion(() => module.Invocations["showModal"].Should().ContainSingle());
        module.Invocations["close"].Should().BeEmpty();
    }

    [Fact]
    public async Task CloseButton_Closes_AndRaisesOnClosed()
    {
        var module = JSInterop.SetupModule(DRAWER_MODULE);
        var cut = RenderDrawer();
        await cut.InvokeAsync(() => cut.Instance.Display());

        await cut.Find("dialog button[title=Close]").ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => module.Invocations["close"].Should().ContainSingle());
        _closed.Should().Be(1);
    }

    [Fact]
    public async Task Cancel_Closes_AndRaisesOnClosed()
    {
        var module = JSInterop.SetupModule(DRAWER_MODULE);
        var cut = RenderDrawer();
        await cut.InvokeAsync(() => cut.Instance.Display());

        // Escape, or a click on the backdrop when CloseOnBackdropClick is on: the script sends the cancel event.
        await cut.Find("dialog").TriggerEventAsync("oncancel", EventArgs.Empty);

        cut.WaitForAssertion(() => module.Invocations["close"].Should().ContainSingle());
        _closed.Should().Be(1);
    }

    [Fact]
    public async Task BrowserClosedIt_Closes_AndRaisesOnClosed()
    {
        var module = JSInterop.SetupModule(DRAWER_MODULE);
        var cut = RenderDrawer();
        await cut.InvokeAsync(() => cut.Instance.Display());
        cut.WaitForAssertion(() => module.Invocations["showModal"].Should().ContainSingle());

        // The browser closed the dialog on its own, as Chrome does on a second Escape after a cancelled one; isOpen
        // answers false.
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        _closed.Should().Be(1);
        module.Invocations["close"].Should().BeEmpty("the dialog is closed already");

        await cut.InvokeAsync(() => cut.Instance.Display());

        cut.WaitForAssertion(() => module.Invocations["showModal"].Should().HaveCount(2, "the drawer knows it is closed"));
    }

    [Fact]
    public async Task BrowserClosedIt_WithoutCanClose_DoesNotShowItAgainFirst()
    {
        var module = JSInterop.SetupModule(DRAWER_MODULE);
        var isOpen = module.Setup<bool>("isOpen", _ => true);
        var cut = RenderDrawer();
        await cut.InvokeAsync(() => cut.Instance.Display());
        cut.WaitForAssertion(() => module.Invocations["showModal"].Should().ContainSingle());

        // The script answers after the event, as it does in a browser.
        _ = cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);
        await cut.InvokeAsync(() => isOpen.SetResult(false));

        cut.WaitForAssertion(() => _closed.Should().Be(1));
        module.Invocations["showModal"].Should().ContainSingle("nothing asks, so the drawer doesn't come back before it closes");
        module.Invocations["close"].Should().BeEmpty();
    }

    [Fact]
    public async Task OwnHide_ItsCloseEvent_RaisesNoSecondOnClosed()
    {
        var module = JSInterop.SetupModule(DRAWER_MODULE);
        var cut = RenderDrawer();
        await cut.InvokeAsync(() => cut.Instance.Display());
        await cut.InvokeAsync(() => cut.Instance.Hide());

        // The close() the drawer sent makes the browser fire close.
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        _closed.Should().Be(1);
        module.Invocations["close"].Should().ContainSingle();
    }

    [Fact]
    public async Task FailingScriptImport_OpensWithTheOpenAttribute_AndLogs()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        Services.AddSingleton<IJSRuntime>(new ImportFailingJsRuntime());
        var cut = RenderDrawer();

        await cut.InvokeAsync(() => cut.Instance.Display());

        cut.WaitForAssertion(() => cut.Find("dialog").HasAttribute("open").Should().BeTrue("without its script the drawer opens non-modal, but on screen"));
        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("drawer"));

        await cut.InvokeAsync(() => cut.Instance.Hide());

        cut.Find("dialog").HasAttribute("open").Should().BeFalse();
        _closed.Should().Be(1);
    }

    [Fact]
    public async Task DisposedWhileOpen_ClosesTheDialog_AndRaisesNoOnClosed()
    {
        var module = new DisposableJsModule();
        Services.AddSingleton<IJSRuntime>(new ModuleJsRuntime(module));
        var cut = RenderDrawer();
        await cut.InvokeAsync(() => cut.Instance.Display());

        await DisposeComponentsAsync();

        module.Calls.Should().Equal("showModal", "close");
        module.IsDisposed.Should().BeTrue();
        module.CallsAfterDispose.Should().BeEmpty();
        _closed.Should().Be(0, "disposal is not a close");
    }

    [Fact]
    public async Task Subclass_ThatSkipsBaseOnInitialized_StillOpensAndCloses()
    {
        var module = JSInterop.SetupModule(DRAWER_MODULE);
        var cut = Render<DrawerSkippingBaseInitialization>(p => p
            .Add(x => x.Id, "drw")
            .Add(x => x.Heading, "Settings"));

        await cut.InvokeAsync(() => cut.Instance.Display());
        cut.WaitForAssertion(() => module.Invocations["showModal"].Should().ContainSingle());
        await cut.InvokeAsync(() => cut.Instance.Hide());

        cut.WaitForAssertion(() => module.Invocations["close"].Should().ContainSingle());
    }

    [Fact]
    public async Task HideAfterDisposal_RaisesNoOnClosed()
    {
        JSInterop.SetupModule(DRAWER_MODULE);
        var cut = RenderDrawer();
        var drawer = cut.Instance;
        await cut.InvokeAsync(() => drawer.Display());
        await DisposeComponentsAsync();

        // An app that saves, then hides the drawer, after the user left the page.
        await cut.InvokeAsync(() => drawer.Hide());

        _closed.Should().Be(0, "disposal is not a close");
    }

    [Fact]
    public async Task OnClosedThrows_IsLogged_AndTheDrawerOpensAgain()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var module = JSInterop.SetupModule(DRAWER_MODULE);
        var cut = Render<MaviDrawer>(p => p
            .Add(x => x.Id, "drw")
            .Add(x => x.Heading, "Settings")
            .Add(x => x.OnClosed, () => throw new InvalidOperationException("app failed"))
            .AddChildContent("<p>Body text</p>"));
        await cut.InvokeAsync(() => cut.Instance.Display());

        var hide = async () => await cut.InvokeAsync(() => cut.Instance.Hide());

        await hide.Should().NotThrowAsync();
        logs.Entries.Should().Contain(entry => entry.Level >= LogLevel.Warning && entry.Message.Contains("drw"));
        cut.WaitForAssertion(() => module.Invocations["close"].Should().ContainSingle());

        await cut.InvokeAsync(() => cut.Instance.Display());

        cut.WaitForAssertion(() => module.Invocations["showModal"].Should().HaveCount(2));
    }

    [Fact]
    public void Drawer_RendersNoRazorDirectiveAsAPlainAttribute()
    {
        var cut = RenderDrawer();

        cut.Find("dialog").Attributes.Select(attribute => attribute.Name).Should().NotContain(name => name.StartsWith('@'));
        cut.Find("dialog").HasAttribute("blazor:oncancel").Should().BeTrue();
        cut.Find("dialog").HasAttribute("blazor:onclose").Should().BeTrue();
    }

    private IRenderedComponent<MaviDrawer> RenderDrawer() =>
        Render<MaviDrawer>(p => p
            .Add(x => x.Id, "drw")
            .Add(x => x.Heading, "Settings")
            .Add(x => x.OnClosed, () => _closed++)
            .AddChildContent("<p>Body text</p>"));
}
