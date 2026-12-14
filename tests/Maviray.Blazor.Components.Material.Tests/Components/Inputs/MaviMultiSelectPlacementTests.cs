using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The multi-select's script places the open popup, its Select All bar and its list, from the field's outlined box,
///     with fixed coordinates, so a scrolling container such as a drawer's body can't clip it, and keeps it there until
///     the list closes.
/// </summary>
public class MaviMultiSelectPlacementTests : ComponentTestBase
{
    private const string ID = "fruit";
    private const string LISTBOX = "#fruit-listbox";
    private const string MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDropDownJsInterop.js";

    private static readonly string[] Fruits = ["Apple", "Banana", "Blueberry", "Cherry"];

    private List<string>? _value = [];
    private ElementReferenceNames _references = null!;

    public MaviMultiSelectPlacementTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
    }

    [Fact]
    public void ClosedList_IsNotPlaced_AndOpeningPlacesItOnce()
    {
        var module = JSInterop.SetupModule(MODULE);
        var cut = RenderMultiSelect();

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
        var module = JSInterop.SetupModule(MODULE);
        var cut = RenderMultiSelect();

        Trigger(cut).Click();
        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(1));
        module.Invocations["releaseListbox"].Should().BeEmpty();

        Trigger(cut).KeyDown(Key.Escape);

        cut.WaitForAssertion(() => module.Invocations["releaseListbox"].Should().HaveCount(1, "a closed list stops following its field"));
        _references.NameOf(module.Invocations["releaseListbox"][0].Arguments[0]).Should().Be(ID);

        Trigger(cut).Click();

        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(2, "each opening is placed"));
    }

    // The list stays open while options are chosen. Each choice renders the popup again, and the script already keeps
    // it beside its field, so placing it again would only send calls.
    [Fact]
    public void ChoosingOptionsWhileOpen_DoesNotPlaceItAgain()
    {
        var module = JSInterop.SetupModule(MODULE);
        var cut = RenderMultiSelect();

        Trigger(cut).Click();
        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(1));

        cut.Find($"#{ID}-option-0").Click();
        cut.Find($"#{ID}-option-1").Click();

        _value.Should().HaveCount(2);
        cut.FindAll(LISTBOX).Should().ContainSingle("the list stays open while options are chosen");
        module.Invocations["placeListbox"].Should().HaveCount(1);
        module.Invocations["releaseListbox"].Should().BeEmpty();
    }

    [Fact]
    public async Task DisposedWhileOpen_SendsTheReleaseBeforeAwaitingAnything()
    {
        var module = JSInterop.SetupModule(MODULE);
        var release = module.SetupVoid("releaseListbox", _ => true);
        var outsideClick = module.SetupVoid("disposeDropdown", _ => true);
        var cut = RenderMultiSelect();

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

    [Fact]
    public void FailingPlacement_LeavesTheListPlacedByItsClasses_AndIsLogged()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var module = JSInterop.SetupModule(MODULE);
        module.SetupVoid("placeListbox", _ => true).SetException(new JSException("the script failed"));
        var cut = RenderMultiSelect();

        Trigger(cut).Click();

        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(1));
        cut.Find("[data-mavi-popup]").ClassList.Should().Contain("absolute", "without the script the classes place the list below its field");
        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("clip"),
            "the warning says a scrolling container may clip the list");
    }

    // aria-controls names the list that scrolls, under the Select All bar. The script moves the whole popup and cuts
    // only the list.
    [Fact]
    public void PopupAndItsList_AreMarkedForTheScript()
    {
        var cut = RenderMultiSelect();

        Trigger(cut).Click();

        var popup = cut.FindAll("[data-mavi-popup]").Should().ContainSingle().Subject;
        var list = popup.QuerySelector(LISTBOX);
        list.Should().NotBeNull("the popup holds the list the trigger controls");
        list.HasAttribute("data-mavi-popup-scroller").Should().BeTrue("the script shortens the list when the room is short");
        popup.QuerySelectorAll("[data-mavi-popup-scroller]").Should().ContainSingle();
    }

    private IRenderedComponent<MaviMultiSelect<string, string>> RenderMultiSelect()
    {
        var cut = Render<MaviMultiSelect<string, string>>(p => p
            .Add(x => x.Id, ID)
            .Bind(x => x.Value, _value, v => _value = v)
            .Add(x => x.Items, Fruits));
        _references = ElementReferenceNames.Track(cut);
        return cut;
    }

    private static AngleSharp.Dom.IElement Trigger(IRenderedComponent<MaviMultiSelect<string, string>> cut) => cut.Find($"#{ID}");
}
