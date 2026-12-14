using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The autocomplete's script places the list of results from the field's outlined box, with fixed coordinates, so a
///     scrolling container such as a drawer's body can't clip it, and keeps it there, through new results, until the
///     list closes.
/// </summary>
public class MaviAutoCompletePlacementTests : ComponentTestBase
{
    private const string ID = "owner";
    private const string LISTBOX = "#owner-listbox";
    private const string MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDropDownJsInterop.js";
    private const int DEBOUNCE = 300;

    private static readonly string[] Members = ["Ana", "Anton", "Joanna"];

    private readonly Dictionary<string, TaskCompletionSource<IEnumerable<string>>> _pendingSearches = new();
    private readonly FakeTimeProvider _time = new();
    private string? _value;
    private ElementReferenceNames _references = null!;

    public MaviAutoCompletePlacementTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(_time);
    }

    // While the search waits and runs, the field renders its spinner but no list. The list is placed at the render
    // that shows it: a placement before it would find nothing to place.
    [Fact]
    public async Task List_IsPlacedAtTheRenderThatShowsIt_NotBefore()
    {
        var module = JSInterop.SetupModule(MODULE);
        var cut = RenderAutoComplete(ControlledSearch, DEBOUNCE);

        var typing = Type(cut, "a");
        _time.Advance(TimeSpan.FromMilliseconds(DEBOUNCE));
        WaitForAssertion(() => _pendingSearches.Should().ContainKey("a"));

        cut.FindAll(LISTBOX).Should().BeEmpty();
        module.Invocations["placeListbox"].Should().BeEmpty("no list shows while the search runs");

        _pendingSearches["a"].SetResult(Members);
        await typing;

        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(1));
        _references.NameOf(module.Invocations["placeListbox"][0].Arguments[0]).Should().Be(ID, "the script finds the list and the field from the input");
    }

    // New results change the list's size, which the script follows on its own. The list stays shown meanwhile.
    [Fact]
    public async Task NewResultsWhileOpen_DoNotPlaceItAgain()
    {
        var module = JSInterop.SetupModule(MODULE);
        var cut = RenderAutoComplete(ControlledSearch);

        var typing = Type(cut, "a");
        _pendingSearches["a"].SetResult(Members);
        await typing;
        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(1));

        typing = Type(cut, "an");
        _pendingSearches["an"].SetResult(["Ana", "Anton"]);
        await typing;

        cut.WaitForAssertion(() => cut.FindAll("[role=option]").Should().HaveCount(2));
        module.Invocations["placeListbox"].Should().HaveCount(1);
        module.Invocations["releaseListbox"].Should().BeEmpty();
    }

    [Fact]
    public async Task Closing_ReleasesIt()
    {
        var module = JSInterop.SetupModule(MODULE);
        var cut = RenderAutoComplete(SearchMembers);

        await Type(cut, "a");
        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(1));
        module.Invocations["releaseListbox"].Should().BeEmpty();

        await Input(cut).KeyDownAsync(Key.Escape);

        cut.FindAll(LISTBOX).Should().BeEmpty();
        cut.WaitForAssertion(() => module.Invocations["releaseListbox"].Should().HaveCount(1, "a closed list stops following its field"));
        _references.NameOf(module.Invocations["releaseListbox"][0].Arguments[0]).Should().Be(ID);
    }

    // Both cleanups find the input by its element. Once the render batch that removes the field reaches the browser, a
    // call finds nothing, so disposal sends both before it awaits either.
    [Fact]
    public async Task DisposedWhileOpen_SendsBothCleanupsBeforeAwaitingAnything()
    {
        var module = JSInterop.SetupModule(MODULE);
        var release = module.SetupVoid("releaseListbox", _ => true);
        var keys = module.SetupVoid("disposeAutocompleteInput", _ => true);
        var cut = RenderAutoComplete(SearchMembers);

        await Input(cut).FocusAsync(new());
        module.Invocations["initializeAutocompleteInput"].Should().HaveCount(1);
        await Type(cut, "a");
        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(1));

        var disposing = DisposeComponentsAsync();

        module.Invocations["releaseListbox"].Should().HaveCount(1, "the list stops following its field before anything is awaited");
        module.Invocations["disposeAutocompleteInput"].Should().HaveCount(1);

        release.SetVoidResult();
        keys.SetVoidResult();
        await disposing;
    }

    [Fact]
    public async Task FailingPlacement_LeavesTheListPlacedByItsClasses_AndIsLogged()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var module = JSInterop.SetupModule(MODULE);
        module.SetupVoid("placeListbox", _ => true).SetException(new JSException("the script failed"));
        var cut = RenderAutoComplete(SearchMembers);

        await Type(cut, "a");

        cut.WaitForAssertion(() => module.Invocations["placeListbox"].Should().HaveCount(1));
        cut.Find(LISTBOX).ClassList.Should().Contain("absolute", "without the script the classes place the list below its field");
        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("clip"),
            "the warning says a scrolling container may clip the list");
    }

    [Fact]
    public async Task ListAndItsScroller_AreMarkedForTheScript()
    {
        var cut = RenderAutoComplete(SearchMembers);

        await Type(cut, "a");

        var popup = cut.Find(LISTBOX);
        popup.HasAttribute("data-mavi-popup").Should().BeTrue("the script moves the popup");
        var scroller = popup.QuerySelector("[data-mavi-popup-scroller]");
        scroller.Should().NotBeNull("the script shortens the part that scrolls when the room is short");
        scroller.QuerySelectorAll("[role=option]").Should().HaveCount(Members.Length, "it scrolls every option");
    }

    private static Task<IEnumerable<string>> SearchMembers(string query) =>
        Task.FromResult<IEnumerable<string>>(Members.Where(m => m.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList());

    private Task<IEnumerable<string>> ControlledSearch(string query)
    {
        var search = new TaskCompletionSource<IEnumerable<string>>();
        _pendingSearches[query] = search;
        return search.Task;
    }

    private IRenderedComponent<MaviAutoComplete<string>> RenderAutoComplete(Func<string, Task<IEnumerable<string>>> search, int debounceDelay = 0)
    {
        var cut = Render<MaviAutoComplete<string>>(p => p
            .Add(x => x.Id, ID)
            .Bind(x => x.Value, _value, v => _value = v)
            .Add(x => x.OnSearch, search)
            .Add(x => x.DebounceDelay, debounceDelay));
        _references = ElementReferenceNames.Track(cut);
        return cut;
    }

    private static Task Type(IRenderedComponent<MaviAutoComplete<string>> cut, string text) =>
        Input(cut).InputAsync(new() { Value = text });

    private static AngleSharp.Dom.IElement Input(IRenderedComponent<MaviAutoComplete<string>> cut) => cut.Find($"input#{ID}");
}
