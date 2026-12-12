using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.Editors.Wysiwyg;
using Maviray.Blazor.Components.Material.Components.Interop;
using Maviray.Blazor.Components.Material.Components.Menus;
using Maviray.Blazor.Components.Material.Components.Tables;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components;

/// <summary>
///     Popups listen for clicks outside themselves only while they are open. A closed popup must
///     not register a document listener, because every page click would otherwise call into .NET
///     (one server round-trip per closed popup on Blazor Server).
/// </summary>
public class OutsideClickListenerTests : ComponentTestBase
{
    private const string DROPDOWN_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDropDownJsInterop.js";
    private const string DATE_PICKER_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDatePickerJsInterop.js";
    private const string REGISTER_GLOBAL = "registerGlobalOutsideClickListener";
    private const string UNREGISTER_GLOBAL = "unregisterGlobalOutsideClickListener";

    public OutsideClickListenerTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task FailedAttach_IsReported_NotThrown_AndLeavesTheListenerDetached()
    {
        var listener = new OutsideClickListener();
        JSException? reported = null;

        await listener.SyncAsync(
            () => true,
            () => throw new JSException("the script failed"),
            () => ValueTask.CompletedTask,
            ex => reported = ex);

        reported.Should().NotBeNull();
        listener.IsAttached.Should().BeFalse();

        var attached = false;
        await listener.SyncAsync(() => true, () => { attached = true; return ValueTask.CompletedTask; }, () => ValueTask.CompletedTask);
        attached.Should().BeTrue("the next sync tries again");
        listener.IsAttached.Should().BeTrue();
    }

    public static TheoryData<Exception> GoneFailures => new()
    {
        new JSDisconnectedException("the circuit is gone"),
        new ObjectDisposedException("the module"),
        new TaskCanceledException("the call timed out while the client was away")
    };

    // A sync runs from OnAfterRenderAsync, where an escaping exception ends a Blazor Server circuit. A circuit that
    // is gone, or a module or .NET reference disposed while a call was on its way, leaves nothing to manage: it is
    // neither thrown nor reported as a script failure.
    [Theory]
    [MemberData(nameof(GoneFailures))]
    public async Task GoneCircuitOrModule_IsNeitherThrownNorReported(Exception failure)
    {
        var listener = new OutsideClickListener();
        var reported = new List<JSException>();
        var listening = true;

        var attach = async () => await listener.SyncAsync(() => listening, () => throw failure, () => ValueTask.CompletedTask, reported.Add);
        await attach.Should().NotThrowAsync();
        listener.IsAttached.Should().BeFalse();

        await listener.SyncAsync(() => listening, () => ValueTask.CompletedTask, () => ValueTask.CompletedTask);
        listening = false;
        var detach = async () => await listener.SyncAsync(() => listening, () => ValueTask.CompletedTask, () => throw failure, reported.Add);
        await detach.Should().NotThrowAsync();

        reported.Should().BeEmpty();
    }

    [Fact]
    public async Task Dropdown_ListensOnlyWhileOpen()
    {
        var module = JSInterop.SetupModule(DROPDOWN_MODULE);
        string? value = null;
        var cut = Render<MaviDropdown<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, ["apple"]));

        module.Invocations["initializeDropdown"].Should().BeEmpty();

        cut.Find("[role=combobox]").Click();
        cut.WaitForAssertion(() => module.Invocations["initializeDropdown"].Should().HaveCount(1));

        await cut.InvokeAsync(cut.Instance.CloseFromJs);
        cut.WaitForAssertion(() => module.Invocations["disposeDropdown"].Should().HaveCount(1));
    }

    [Fact]
    public async Task MultiSelect_ListensOnlyWhileOpen()
    {
        var module = JSInterop.SetupModule(DROPDOWN_MODULE);
        List<string>? value = [];
        var cut = Render<MaviMultiSelect<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, ["apple"]));

        module.Invocations["initializeDropdown"].Should().BeEmpty();

        cut.Find("[role=combobox]").Click();
        cut.WaitForAssertion(() => module.Invocations["initializeDropdown"].Should().HaveCount(1));

        await cut.InvokeAsync(cut.Instance.CloseFromJs);
        cut.WaitForAssertion(() => module.Invocations["disposeDropdown"].Should().HaveCount(1));
    }

    [Fact]
    public async Task DateInput_ListensOnlyWhileCalendarIsOpen()
    {
        var module = JSInterop.SetupModule(DATE_PICKER_MODULE);
        var value = new DateTime(2026, 3, 9);
        var cut = Render<MaviInputDate<DateTime>>(p => p.Bind(x => x.Value, value, v => value = v));

        module.Invocations["initializeDatePicker"].Should().BeEmpty();

        cut.Find("button[aria-label='Choose date']").Click();
        cut.WaitForAssertion(() => module.Invocations["initializeDatePicker"].Should().HaveCount(1));

        await cut.InvokeAsync(cut.Instance.CloseCalendar);
        cut.WaitForAssertion(() => module.Invocations["disposeDatePicker"].Should().HaveCount(1));
    }

    // The cleanups find their elements by reference. Once the render batch that removes the field reaches the browser,
    // a call finds nothing, so disposal sends both before it awaits either: the document click listener must not stay
    // behind, calling a disposed .NET object on every later click.
    [Fact]
    public async Task Dropdown_DisposedWhileOpen_SendsBothCleanupsBeforeAwaitingEither()
    {
        var module = JSInterop.SetupModule(DROPDOWN_MODULE);
        var keysCleanup = module.SetupVoid("disposeCombobox", _ => true);
        var listenerCleanup = module.SetupVoid("disposeDropdown", _ => true);
        string? value = null;
        var cut = Render<MaviDropdown<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, ["apple"]));

        await AssertCleanupsAreSentTogetherAsync(cut.Find("[role=combobox]"), module, keysCleanup, listenerCleanup);
    }

    [Fact]
    public async Task MultiSelect_DisposedWhileOpen_SendsBothCleanupsBeforeAwaitingEither()
    {
        var module = JSInterop.SetupModule(DROPDOWN_MODULE);
        var keysCleanup = module.SetupVoid("disposeCombobox", _ => true);
        var listenerCleanup = module.SetupVoid("disposeDropdown", _ => true);
        List<string>? value = [];
        var cut = Render<MaviMultiSelect<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, ["apple"]));

        await AssertCleanupsAreSentTogetherAsync(cut.Find("[role=combobox]"), module, keysCleanup, listenerCleanup);
    }

    // On Blazor Server a list can open, close and its component go while the listener's attach is still on its way.
    // When the attach completes, the listener finds the list closed and detaches: nothing may reach the disposed
    // module, because the ObjectDisposedException would end the circuit.
    [Fact]
    public async Task Dropdown_ClosedAndDisposedWhileAttaching_NothingReachesTheDisposedModule()
    {
        var module = new DisposableJsModule();
        var completeAttach = module.Hold("initializeDropdown");
        Services.AddSingleton<IJSRuntime>(new ModuleJsRuntime(module));
        string? value = null;
        var cut = Render<MaviDropdown<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, ["apple"]));

        cut.Find("[role=combobox]").Click();
        cut.Find("[role=combobox]").KeyDown(Key.Escape);
        cut.Find("[role=combobox]").GetAttribute("aria-expanded").Should().Be("false");

        await AssertNothingReachesTheDisposedModuleAsync(module, completeAttach);
    }

    [Fact]
    public async Task MultiSelect_ClosedAndDisposedWhileAttaching_NothingReachesTheDisposedModule()
    {
        var module = new DisposableJsModule();
        var completeAttach = module.Hold("initializeDropdown");
        Services.AddSingleton<IJSRuntime>(new ModuleJsRuntime(module));
        List<string>? value = [];
        var cut = Render<MaviMultiSelect<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, ["apple"]));

        cut.Find("[role=combobox]").Click();
        cut.Find("[role=combobox]").KeyDown(Key.Escape);
        cut.Find("[role=combobox]").GetAttribute("aria-expanded").Should().Be("false");

        await AssertNothingReachesTheDisposedModuleAsync(module, completeAttach);
    }

    [Fact]
    public async Task DateInput_ClosedAndDisposedWhileAttaching_NothingReachesTheDisposedModule()
    {
        var module = new DisposableJsModule();
        var completeAttach = module.Hold("initializeDatePicker");
        Services.AddSingleton<IJSRuntime>(new ModuleJsRuntime(module));
        var value = new DateTime(2026, 3, 9);
        var cut = Render<MaviInputDate<DateTime>>(p => p.Bind(x => x.Value, value, v => value = v));

        cut.Find("button[aria-label='Choose date']").Click();
        module.Calls.Should().Contain("initializeDatePicker");
        await cut.InvokeAsync(cut.Instance.CloseCalendar);

        await AssertNothingReachesTheDisposedModuleAsync(module, completeAttach);
    }

    [Fact]
    public async Task Table_ListensOnlyWhileAContextMenuIsOpen()
    {
        var cut = Render<MaviInMemoryTable>(p => p
            .Add(x => x.ConstructContextMenu, () => Task.FromResult<IEnumerable<MaviTableContextMenuItem>>(
                [new MaviTableContextMenuItem { Id = "export", Title = "Export" }])));

        JSInterop.Invocations[REGISTER_GLOBAL].Should().BeEmpty();

        cut.Find($"[data-context-menu-id='{cut.Instance.ContextMenuId}'] button").Click();
        cut.WaitForAssertion(() => JSInterop.Invocations[REGISTER_GLOBAL].Should().HaveCount(1));

        // The open menu listens for the click, and closes on one outside it.
        var menu = cut.FindComponent<MaviMenuPopup>();
        await cut.InvokeAsync(() => menu.Instance.HandleOutsideClick(string.Empty));
        cut.WaitForAssertion(() => JSInterop.Invocations[UNREGISTER_GLOBAL].Should().HaveCount(1));
    }

    [Fact]
    public async Task Editor_ListensOnlyWhileAPopoverIsOpen()
    {
        var cut = Render<WysiwygEditor>();

        JSInterop.Invocations[REGISTER_GLOBAL].Should().BeEmpty();

        await cut.Find("[data-mavi-popover-toggle='style']").ClickAsync(new());
        cut.WaitForAssertion(() => JSInterop.Invocations[REGISTER_GLOBAL].Should().HaveCount(1));

        await cut.Find("[data-mavi-popover-toggle='style']").ClickAsync(new());
        cut.WaitForAssertion(() => JSInterop.Invocations[UNREGISTER_GLOBAL].Should().HaveCount(1));
    }

    // Focuses the trigger, which attaches the keys, and opens the list, which attaches the click listener. While
    // neither cleanup has completed, both must have been sent.
    private async Task AssertCleanupsAreSentTogetherAsync(
        AngleSharp.Dom.IElement trigger,
        BunitJSModuleInterop module,
        JSRuntimeInvocationHandler keysCleanup,
        JSRuntimeInvocationHandler listenerCleanup)
    {
        trigger.Focus();
        trigger.Click();
        module.Invocations["initializeCombobox"].Should().HaveCount(1);
        module.Invocations["initializeDropdown"].Should().HaveCount(1);

        var disposing = DisposeComponentsAsync();

        module.Invocations["disposeCombobox"].Should().HaveCount(1);
        module.Invocations["disposeDropdown"].Should().HaveCount(1, "the listener's cleanup is sent before any cleanup is awaited");

        keysCleanup.SetVoidResult();
        listenerCleanup.SetVoidResult();
        await disposing;
    }

    // Disposes the component, then completes the held attach on the renderer's dispatcher and lets the listener's
    // continuation run.
    private async Task AssertNothingReachesTheDisposedModuleAsync(DisposableJsModule module, Action completeAttach)
    {
        await DisposeComponentsAsync();
        module.IsDisposed.Should().BeTrue();

        await Renderer.Dispatcher.InvokeAsync(completeAttach);
        await Renderer.Dispatcher.InvokeAsync(() => { });

        Renderer.UnhandledException.IsCompleted.Should().BeFalse("an exception after disposal would end a Blazor Server circuit");
        module.CallsAfterDispose.Should().BeEmpty();
    }
}
