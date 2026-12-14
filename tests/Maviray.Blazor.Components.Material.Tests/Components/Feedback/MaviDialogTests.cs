using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

/// <summary>
///     The dialog is a native &lt;dialog&gt; that a small script opens with showModal(), so the browser traps focus,
///     makes the page inert, sends Escape as a cancel event and returns focus. Escape acts like the close button, except
///     while the dialog is busy. The component's state decides whether the dialog is open, and the page follows it.
/// </summary>
public class MaviDialogTests : ComponentTestBase
{
    private const string DIALOG_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDialogJsInterop.js";
    private const string FOCUS = "Blazor._internal.domWrapper.focus";

    private readonly List<DialogButtonClick> _clicked = [];

    public MaviDialogTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task Display_RendersNativeDialogAndCallsShowModal()
    {
        var module = JSInterop.SetupModule(DIALOG_MODULE);
        var cut = RenderDialog();

        module.Invocations["showModal"].Should().BeEmpty("a hidden dialog isn't opened");

        await cut.InvokeAsync(() => cut.Instance.Display());

        var dialog = cut.Find("dialog");
        dialog.Id.Should().Be("dlg");
        dialog.HasAttribute("open").Should().BeFalse("showModal opens it, as a modal dialog");
        dialog.TextContent.Should().Contain("Body text");
        cut.WaitForAssertion(() => module.Invocations["showModal"].Should().ContainSingle()
            .Which.Arguments.Should().ContainSingle().Which.Should().BeOfType<ElementReference>());
        module.Invocations["close"].Should().BeEmpty();
        JSInterop.Invocations[FOCUS].Should().BeEmpty("showModal focuses the first control, so the dialog moves no focus itself");

        cut.Render(p => p.Add(x => x.Class, "my-dialog"));

        module.Invocations["showModal"].Should().ContainSingle("a render of an open dialog doesn't open it again");
    }

    [Fact]
    public async Task Subclass_ThatSkipsBaseOnInitialized_StillOpensAndCloses()
    {
        var module = JSInterop.SetupModule(DIALOG_MODULE);
        var cut = Render<DialogSkippingBaseInitialization>(p => p.Add(x => x.Id, "dlg"));

        await cut.InvokeAsync(() => cut.Instance.Display());
        cut.WaitForAssertion(() => module.Invocations["showModal"].Should().ContainSingle());
        await cut.InvokeAsync(() => cut.Instance.Hide());

        cut.WaitForAssertion(() => module.Invocations["close"].Should().ContainSingle());
    }

    [Fact]
    public async Task Title_NamesDialog()
    {
        var cut = RenderDialog();

        await cut.InvokeAsync(() => cut.Instance.Display(new MaviDialogBaseParameters { Title = "Delete item?" }));

        var heading = cut.Find("dialog h2");
        heading.Id.Should().Be("dlg-title");
        heading.TextContent.Trim().Should().Be("Delete item?");
        cut.Find("dialog").GetAttribute("aria-labelledby").Should().Be("dlg-title");
    }

    [Fact]
    public async Task DisplayWithTitle_ShowsHeadingAndNamesDialog()
    {
        var cut = RenderDialog();

        await cut.InvokeAsync(() => cut.Instance.Display("Delete item?"));

        cut.Find("dialog h2").TextContent.Trim().Should().Be("Delete item?");
        cut.Find("dialog h2").Id.Should().Be("dlg-title");
        cut.Find("dialog").GetAttribute("aria-labelledby").Should().Be("dlg-title");

        await cut.InvokeAsync(() => cut.Instance.Hide());
        await cut.InvokeAsync(() => cut.Instance.Display("Discard changes?", _ => Task.CompletedTask));

        cut.Find("dialog h2").TextContent.Trim().Should().Be("Discard changes?", "the overload with a callback takes a title too");
        cut.Find("dialog").GetAttribute("aria-labelledby").Should().Be("dlg-title");
    }

    [Fact]
    public async Task NoTitle_RendersNoEmptyHeading_AndKeepsTheCloseButton()
    {
        var cut = RenderDialog();

        await cut.InvokeAsync(() => cut.Instance.Display(new MaviDialogBaseParameters { Title = null }));

        cut.FindAll("dialog h2").Should().BeEmpty();
        cut.Find("dialog").HasAttribute("aria-labelledby").Should().BeFalse("an empty heading would give the dialog an empty name");
        cut.FindAll("dialog button[title=Close]").Should().ContainSingle();
    }

    [Fact]
    public async Task Cancel_ActsAsCloseButton()
    {
        var module = JSInterop.SetupModule(DIALOG_MODULE);
        var cut = RenderDialog();
        DialogButtonClick? reported = null;
        await cut.InvokeAsync(() => cut.Instance.Display(clicked =>
        {
            reported = clicked;
            return Task.CompletedTask;
        }));

        await cut.Find("dialog").TriggerEventAsync("oncancel", EventArgs.Empty);

        _clicked.Should().Equal(DialogButtonClick.Close);
        reported.Should().Be(DialogButtonClick.Close);
        cut.WaitForAssertion(() => module.Invocations["close"].Should().ContainSingle());
    }

    [Fact]
    public void Dialog_RendersNoRazorDirectiveAsAPlainAttribute()
    {
        var cut = RenderDialog();

        // Razor emits @oncancel:preventDefault as a plain attribute (its compiler offers only oncancel's
        // stopPropagation), so the dialog's script cancels the default of the cancel event instead.
        cut.Find("dialog").Attributes.Select(attribute => attribute.Name).Should().NotContain(name => name.StartsWith('@'));
        cut.Find("dialog").HasAttribute("blazor:oncancel").Should().BeTrue();
        cut.Find("dialog").HasAttribute("blazor:onclose").Should().BeTrue();
    }

    [Fact]
    public async Task Cancel_WhileBusy_StaysOpen()
    {
        var module = JSInterop.SetupModule(DIALOG_MODULE);
        var cut = RenderDialog();
        await cut.InvokeAsync(() => cut.Instance.Display());
        await cut.InvokeAsync(() => cut.Instance.SetBusy());

        await cut.Find("dialog").TriggerEventAsync("oncancel", EventArgs.Empty);

        _clicked.Should().BeEmpty();
        module.Invocations["close"].Should().BeEmpty();

        await cut.InvokeAsync(() => cut.Instance.SetIdle());
        await cut.Find("dialog").TriggerEventAsync("oncancel", EventArgs.Empty);

        _clicked.Should().Equal(DialogButtonClick.Close);
        cut.WaitForAssertion(() => module.Invocations["close"].Should().ContainSingle());
    }

    // A click on the backdrop is detected by the dialog's script, which sends the dialog the cancel event that Escape
    // sends. The script reads the flag at click time, and finds the backdrop by the wrapper's data-mavi-backdrop.
    [Fact]
    public async Task CloseOnBackdropClick_Default_RendersNoFlag()
    {
        var cut = RenderDialog();

        await cut.InvokeAsync(() => cut.Instance.Display());

        cut.Find("dialog").HasAttribute("data-close-on-backdrop").Should().BeFalse();
    }

    [Fact]
    public async Task CloseOnBackdropClick_True_RendersFlag()
    {
        var cut = RenderDialog();

        await cut.InvokeAsync(() => cut.Instance.Display(new MaviDialogBaseParameters { CloseOnBackdropClick = true }));

        cut.Find("dialog").GetAttribute("data-close-on-backdrop").Should().Be("true");
    }

    [Fact]
    public async Task Wrapper_IsMarkedAsTheBackdrop()
    {
        var cut = RenderDialog();

        await cut.InvokeAsync(() => cut.Instance.Display());

        cut.Find("dialog").FirstElementChild!.HasAttribute("data-mavi-backdrop").Should().BeTrue();
    }

    [Fact]
    public async Task Hide_CallsClose()
    {
        var module = JSInterop.SetupModule(DIALOG_MODULE);
        var cut = RenderDialog();
        await cut.InvokeAsync(() => cut.Instance.Display());

        await cut.InvokeAsync(() => cut.Instance.Hide());

        cut.WaitForAssertion(() => module.Invocations["close"].Should().ContainSingle());
        module.Invocations["close"][0].Arguments.Should().Equal(module.Invocations["showModal"][0].Arguments);
        _clicked.Should().BeEmpty("Hide is not a button");
    }

    [Fact]
    public async Task HideBeforeFirstRender_DoesNotCallShowModal()
    {
        var module = JSInterop.SetupModule(DIALOG_MODULE);
        MaviDialog dialog = null!;
        var cut = Render(builder =>
        {
            builder.OpenElement(0, "button");
            builder.AddAttribute(1, "id", "display-and-hide");
            builder.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
            {
                // One event: the dialog never renders as visible.
                await dialog.Display();
                await dialog.Hide();
            }));
            builder.CloseElement();
            builder.OpenComponent<MaviDialog>(3);
            builder.AddComponentReferenceCapture(4, component => dialog = (MaviDialog)component);
            builder.CloseComponent();
        });

        cut.Find("#display-and-hide").Click();

        module.Invocations["showModal"].Should().BeEmpty();
        module.Invocations["close"].Should().BeEmpty();

        await cut.InvokeAsync(() => dialog.Display());

        cut.WaitForAssertion(() => module.Invocations["showModal"].Should().ContainSingle("a dialog that renders as visible is opened"));
    }

    [Fact]
    public async Task DisplayAgainAfterHide_CallsShowModalAgain()
    {
        var module = JSInterop.SetupModule(DIALOG_MODULE);
        var cut = RenderDialog();

        await cut.InvokeAsync(() => cut.Instance.Display());
        await cut.InvokeAsync(() => cut.Instance.Hide());
        await cut.InvokeAsync(() => cut.Instance.Display());

        cut.WaitForAssertion(() => module.Invocations["showModal"].Should().HaveCount(2));
        module.Invocations["close"].Should().ContainSingle();
    }

    [Fact]
    public async Task UnexpectedClose_WhileIdle_ActsAsCloseButton()
    {
        var module = JSInterop.SetupModule(DIALOG_MODULE);
        var cut = RenderDialog();
        DialogButtonClick? reported = null;
        await cut.InvokeAsync(() => cut.Instance.Display(clicked =>
        {
            reported = clicked;
            return Task.CompletedTask;
        }));

        // The browser closed the dialog on its own, as Chrome does on a second Escape after a cancelled one.
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        _clicked.Should().Equal(DialogButtonClick.Close);
        reported.Should().Be(DialogButtonClick.Close);
        module.Invocations["close"].Should().BeEmpty("the dialog is closed already");
        module.Invocations["showModal"].Should().ContainSingle("it stays closed");

        await cut.InvokeAsync(() => cut.Instance.Display());

        cut.WaitForAssertion(() => module.Invocations["showModal"].Should().HaveCount(2, "the component knows it is closed"));
    }

    [Fact]
    public async Task UnexpectedClose_WhileBusy_CallsShowModalAgain()
    {
        var module = JSInterop.SetupModule(DIALOG_MODULE);
        var cut = RenderDialog();
        await cut.InvokeAsync(() => cut.Instance.Display());
        await cut.InvokeAsync(() => cut.Instance.SetBusy());

        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        _clicked.Should().BeEmpty();
        cut.WaitForAssertion(() => module.Invocations["showModal"].Should().HaveCount(2, "a busy dialog stays open"));
        module.Invocations["close"].Should().BeEmpty();
    }

    [Fact]
    public async Task OwnHide_ItsCloseEvent_DoesNotActAsCloseButton()
    {
        var module = JSInterop.SetupModule(DIALOG_MODULE);
        var cut = RenderDialog();
        await cut.InvokeAsync(() => cut.Instance.Display());
        await cut.InvokeAsync(() => cut.Instance.Hide());

        // The close() the dialog sent makes the browser fire close.
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        _clicked.Should().BeEmpty();
        module.Invocations["close"].Should().ContainSingle();
        module.Invocations["showModal"].Should().ContainSingle();
    }

    [Fact]
    public async Task CloseButton_ItsCloseEvent_DoesNotRunTheCloseButtonPathAgain()
    {
        var module = JSInterop.SetupModule(DIALOG_MODULE);
        var cut = RenderDialog();
        await cut.InvokeAsync(() => cut.Instance.Display());

        await cut.Find("dialog button[title=Close]").ClickAsync(new MouseEventArgs());
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        _clicked.Should().Equal(DialogButtonClick.Close);
        module.Invocations["close"].Should().ContainSingle();
        module.Invocations["showModal"].Should().ContainSingle();
    }

    [Fact]
    public async Task CloseEventOfAnEarlierClose_ArrivingAfterTheDialogOpenedAgain_LeavesItOpen()
    {
        var module = JSInterop.SetupModule(DIALOG_MODULE);
        module.Setup<bool>("isOpen", _ => true).SetResult(true);
        var cut = RenderDialog();
        await cut.InvokeAsync(() => cut.Instance.Display());
        await cut.InvokeAsync(() => cut.Instance.Hide());
        await cut.InvokeAsync(() => cut.Instance.Display());

        // On WebAssembly the close event of the Hide can arrive after showModal opened the dialog again.
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        _clicked.Should().BeEmpty();
        module.Invocations["isOpen"].Should().ContainSingle();
        module.Invocations["close"].Should().ContainSingle("only the Hide closed it");
        module.Invocations["showModal"].Should().HaveCount(2);
    }

    [Fact]
    public async Task HiddenWhileShowModalIsOnItsWay_ClosesTheDialogOnceItOpens()
    {
        var module = new DisposableJsModule();
        var complete = module.Hold("showModal");
        Services.AddSingleton<IJSRuntime>(new ModuleJsRuntime(module));
        var cut = RenderDialog();

        await cut.InvokeAsync(() => cut.Instance.Display());
        await cut.InvokeAsync(() => cut.Instance.Hide());
        await Renderer.Dispatcher.InvokeAsync(complete);

        cut.WaitForAssertion(() => module.Calls.Should().Equal("showModal", "close"));
    }

    [Fact]
    public async Task FailingScriptImport_DialogStillShows_AndTheFailureIsLoggedAndRetried()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var runtime = new ImportFailingJsRuntime();
        Services.AddSingleton<IJSRuntime>(runtime);
        var cut = RenderDialog();

        await cut.InvokeAsync(() => cut.Instance.Display());

        cut.WaitForAssertion(() => cut.Find("dialog").HasAttribute("open").Should().BeTrue("without its script the dialog opens non-modal, but on screen"));
        cut.Find("dialog").TextContent.Should().Contain("Body text");
        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("dialog"));
        runtime.ImportAttempts.Should().Be(1);

        await cut.InvokeAsync(() => cut.Instance.Hide());

        cut.Find("dialog").HasAttribute("open").Should().BeFalse();

        await cut.InvokeAsync(() => cut.Instance.Display());

        cut.WaitForAssertion(() => runtime.ImportAttempts.Should().Be(2, "the next display tries the script again"));
        cut.WaitForAssertion(() => cut.Find("dialog").HasAttribute("open").Should().BeTrue());

        var dispose = async () => await DisposeComponentsAsync();
        await dispose.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ShowModalFails_DialogOpensWithTheOpenAttribute_AndHideSendsNoClose()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var module = JSInterop.SetupModule(DIALOG_MODULE);
        module.SetupVoid("showModal", _ => true).SetException(new JSException("InvalidStateError"));
        var cut = RenderDialog();

        await cut.InvokeAsync(() => cut.Instance.Display());

        cut.WaitForAssertion(() => cut.Find("dialog").HasAttribute("open").Should().BeTrue());
        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("dialog"));

        await cut.InvokeAsync(() => cut.Instance.Hide());

        cut.Find("dialog").HasAttribute("open").Should().BeFalse();
        module.Invocations["close"].Should().BeEmpty("showModal never opened it");
    }

    [Fact]
    public async Task DisposedWhileOpen_ClosesTheDialogBeforeTheModuleIsDisposed()
    {
        var module = new DisposableJsModule();
        Services.AddSingleton<IJSRuntime>(new ModuleJsRuntime(module));
        var cut = RenderDialog();
        await cut.InvokeAsync(() => cut.Instance.Display());

        await DisposeComponentsAsync();

        module.Calls.Should().Equal("showModal", "close");
        module.IsDisposed.Should().BeTrue();
        module.CallsAfterDispose.Should().BeEmpty();
    }

    [Fact]
    public async Task DisposedWhileShowModalIsOnItsWay_NothingReachesTheDisposedModule()
    {
        var module = new DisposableJsModule();
        var complete = module.Hold("showModal");
        Services.AddSingleton<IJSRuntime>(new ModuleJsRuntime(module));
        var cut = RenderDialog();
        await cut.InvokeAsync(() => cut.Instance.Display());

        await DisposeComponentsAsync();
        await Renderer.Dispatcher.InvokeAsync(complete);
        await Renderer.Dispatcher.InvokeAsync(() => { });

        module.Calls.Should().Equal("showModal");
        module.CallsAfterDispose.Should().BeEmpty();
        Renderer.UnhandledException.IsCompleted.Should().BeFalse("an exception after disposal would end a Blazor Server circuit");
    }

    [Theory]
    [InlineData(BackdropOpacity.Darken, "backdrop:bg-(--color-black)/30")]
    [InlineData(BackdropOpacity.Lighten, "backdrop:bg-(--color-white)/70")]
    [InlineData(BackdropOpacity.None, "backdrop:bg-transparent")]
    public async Task Backdrop_TakesTheOpacityTint(BackdropOpacity opacity, string backdropClass)
    {
        var cut = RenderDialog();

        await cut.InvokeAsync(() => cut.Instance.Display(new MaviDialogBaseParameters { BackdropOpacity = opacity }));

        cut.Find("dialog").ClassList.Should().Contain(backdropClass);
    }

    // The <dialog> is always rendered. A display class in Class or ContainerOverrideCss (flex, grid, block) beats the
    // browser's dialog:not([open]) { display: none }, so the closed dialog would cover the viewport, see-through, and
    // block every click on the page. not-open:hidden keeps a closed dialog hidden whatever its display class.
    [Fact]
    public void ClosedDialog_WithADisplayClass_StaysHidden()
    {
        var cut = Render<MaviDialog>(p => p
            .Add(x => x.Id, "dlg")
            .Add(x => x.Class, "flex")
            .AddChildContent("<p>Body text</p>"));

        var dialog = cut.Find("dialog");
        dialog.HasAttribute("open").Should().BeFalse();
        dialog.ClassList.Should().Contain(["flex", "not-open:hidden"]);
        LibraryStylesheet.Minified().Should().Contain(LibraryStylesheet.ClassSelector("not-open:hidden") + ":not(");
    }

    private IRenderedComponent<MaviDialog> RenderDialog() =>
        Render<MaviDialog>(p => p
            .Add(x => x.Id, "dlg")
            .Add(x => x.DialogButtonClick, args => _clicked.Add(args.ButtonClicked))
            .AddChildContent("<p>Body text</p>"));
}
