using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The dropdown's script places the open list from the field's outlined box, with fixed coordinates, so a scrolling
///     container such as a drawer's body can't clip it, and keeps it there until the list closes.
/// </summary>
public class MaviDropdownPlacementTests : ComponentTestBase
{
    private const string ID = "fruit";
    private const string LISTBOX = "#fruit-listbox";
    private const string DROPDOWN_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDropDownJsInterop.js";

    private static readonly string[] Fruits = ["Apple", "Banana", "Blueberry", "Cherry"];

    private string? _value;
    private ElementReferenceNames _references = null!;

    public MaviDropdownPlacementTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
    }

    [Fact]
    public void ClosedList_IsNotPlaced_AndOpeningPlacesItOnce()
    {
        var module = JSInterop.SetupModule(DROPDOWN_MODULE);
        var cut = RenderDropdown();

        module.Invocations["placeListbox"].Should().BeEmpty("a closed list needs no placing");

        Trigger(cut).Click();

        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(1));
        var arguments = module.Invocations["placeListbox"][0].Arguments;
        arguments.Should().ContainSingle();
        _references.NameOf(arguments[0]).Should().Be(ID, "the script finds the list and the field from the trigger");

        cut.Render();

        module.Invocations["placeListbox"].Should().HaveCount(1, "a list is placed once each time it opens");
    }

    [Fact]
    public void Closing_ReleasesIt_AndOpeningAgainPlacesItAgain()
    {
        var module = JSInterop.SetupModule(DROPDOWN_MODULE);
        var cut = RenderDropdown();

        Trigger(cut).Click();
        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(1));
        module.Invocations["releaseListbox"].Should().BeEmpty();

        Trigger(cut).KeyDown(Key.Escape);

        cut.WaitForAssertion(() => module.Invocations["releaseListbox"].Should().HaveCount(1, "a closed list stops following its field"));
        _references.NameOf(module.Invocations["releaseListbox"][0].Arguments[0]).Should().Be(ID);

        Trigger(cut).Click();

        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(2, "each opening is placed"));
    }

    [Fact]
    public void ClosedWhileTheScriptPlacesIt_IsReleased()
    {
        var module = JSInterop.SetupModule(DROPDOWN_MODULE);
        var placing = module.SetupVoid("placeListbox", _ => true);
        var cut = RenderDropdown();

        Trigger(cut).Click();
        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(1));
        Trigger(cut).KeyDown(Key.Escape);
        cut.FindAll(LISTBOX).Should().BeEmpty();

        placing.SetVoidResult();

        cut.WaitForAssertion(() => module.Invocations["releaseListbox"].Should().HaveCount(1, "the closed list stops following its field"));
    }

    // The script's release finds the field by its element. Once the render batch that removes the field reaches the
    // browser, a call finds nothing, so disposal sends it before it awaits anything: the window's scroll and resize
    // listeners must not stay behind, each forcing a layout read on every scroll.
    [Fact]
    public async Task DisposedWhileOpen_SendsTheReleaseBeforeAwaitingAnything()
    {
        var module = JSInterop.SetupModule(DROPDOWN_MODULE);
        var release = module.SetupVoid("releaseListbox", _ => true);
        var outsideClick = module.SetupVoid("disposeDropdown", _ => true);
        var cut = RenderDropdown();

        Trigger(cut).Click();
        cut.WaitForAssertion(() => module.Invocations["initializeDropdown"].Should().HaveCount(1));
        module.Invocations["placeListbox"].Should().HaveCount(1);

        var disposing = DisposeComponentsAsync();

        module.Invocations["releaseListbox"].Should().HaveCount(1, "the list stops following its field before anything is awaited");
        module.Invocations["disposeDropdown"].Should().HaveCount(1);

        release.SetVoidResult();
        outsideClick.SetVoidResult();
        await disposing;
    }

    // On Blazor Server a list can close and its field go while placeListbox is still on its way. Nothing may reach the
    // disposed module afterwards: the ObjectDisposedException would end the circuit.
    [Fact]
    public async Task DisposedAfterClosingWhileTheScriptPlacesIt_NothingReachesTheDisposedModule()
    {
        var module = new DisposableJsModule();
        var completePlacement = module.Hold("placeListbox");
        Services.AddSingleton<IJSRuntime>(new ModuleJsRuntime(module));
        var cut = RenderDropdown();

        Trigger(cut).Click();
        Trigger(cut).KeyDown(Key.Escape);
        cut.FindAll(LISTBOX).Should().BeEmpty();
        await DisposeComponentsAsync();
        module.IsDisposed.Should().BeTrue();

        await CompleteAfterDisposeAsync(completePlacement);

        module.CallsAfterDispose.Should().BeEmpty();
        Renderer.UnhandledException.IsCompleted.Should().BeFalse("an exception after disposal would end a Blazor Server circuit");
        module.Calls.Where(call => call is "placeListbox" or "releaseListbox").Should()
            .Equal(["placeListbox", "releaseListbox"], "closing the list stopped it following its field");
    }

    [Fact]
    public void FailingPlacement_LeavesTheListPlacedByItsClasses_IsLogged_AndIsTriedAtTheNextOpening()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var module = JSInterop.SetupModule(DROPDOWN_MODULE);
        module.SetupVoid("placeListbox", _ => true).SetException(new JSException("the script failed"));
        var cut = RenderDropdown();

        Trigger(cut).Click();

        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(1));
        cut.Find(LISTBOX).ClassList.Should().Contain("absolute", "without the script the classes place the list below its field");
        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("clip"),
            "the warning says a scrolling container may clip the list");

        Trigger(cut).KeyDown(Key.Escape);
        Trigger(cut).Click();

        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(2, "a failure is not remembered"));
        module.Invocations["releaseListbox"].Should().BeEmpty("nothing was placed");
    }

    [Fact]
    public void FieldBox_IsMarkedForTheScript()
    {
        var cut = RenderDropdown();

        cut.FindAll("[data-mavi-field]").Should().ContainSingle("the script lines the list up with the field's outlined box");
        Trigger(cut).ParentElement!.HasAttribute("data-mavi-field").Should().BeTrue();
    }

    [Fact]
    public void ListAndItsScroller_AreMarkedForTheScript()
    {
        var cut = RenderDropdown();

        Trigger(cut).Click();

        var popup = cut.Find(LISTBOX);
        popup.HasAttribute("data-mavi-popup").Should().BeTrue("the script moves the popup");
        var scroller = popup.QuerySelector("[data-mavi-popup-scroller]");
        scroller.Should().NotBeNull("the script shortens the part that scrolls when the room is short");
        scroller.QuerySelectorAll("[role=option]").Should().NotBeEmpty()
            .And.HaveCount(popup.QuerySelectorAll("[role=option]").Length, "it scrolls every option");
    }

    [Fact]
    public void List_TransitionsItsColorsOnly()
    {
        var cut = RenderDropdown();

        Trigger(cut).Click();

        var classes = cut.Find(LISTBOX).ClassList;
        classes.Should().Contain("transition-colors");
        classes.Should().NotContain("transition-all", "a list the script places would fly in from where its classes put it");
    }

    private IRenderedComponent<MaviDropdown<string, string>> RenderDropdown()
    {
        var cut = Render<MaviDropdown<string, string>>(p => p
            .Add(x => x.Id, ID)
            .Bind(x => x.Value, _value, v => _value = v)
            .Add(x => x.Items, Fruits));
        _references = ElementReferenceNames.Track(cut);
        return cut;
    }

    private static AngleSharp.Dom.IElement Trigger(IRenderedComponent<MaviDropdown<string, string>> cut) => cut.Find($"#{ID}");

    // Completes a held script call on the renderer's dispatcher, and lets the component's continuation run.
    private async Task CompleteAfterDisposeAsync(Action complete)
    {
        await Renderer.Dispatcher.InvokeAsync(complete);
        await Renderer.Dispatcher.InvokeAsync(() => { });
    }
}
