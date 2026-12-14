using System.Globalization;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The calendar's script places the open calendar from the date field's outlined box, with fixed coordinates, so a
///     scrolling container such as a drawer's body can't clip it, and keeps it there until the calendar closes. An opening
///     calendar's day takes focus without waiting for the script, and without scrolling: until the script places it, the
///     calendar sits where a container may clip it, and a day scrolled into view would scroll that container.
/// </summary>
public class MaviDatePickerPlacementTests : ComponentTestBase
{
    private const string MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDatePickerJsInterop.js";
    private const string DIALOG = "[role=dialog]";
    private const string SELECTED = "Tuesday, 8 December 2026";
    private const string NEXT_DAY = "Wednesday, 9 December 2026";

    // The calendar's wrapper. It stays in the page while the calendar is closed, and the script finds the field from it.
    private const string WRAPPER = "DIV relative inline-block";

    private static readonly CultureInfo EnGb = new("en-GB");

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 9, 30, 0, TimeSpan.Zero));
    private DateTime? _value = new DateTime(2026, 12, 8);
    private ElementReferenceNames _references = null!;

    public MaviDatePickerPlacementTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(_time);
    }

    [Fact]
    public void Opening_FocusesTheDayWithoutScrolling_WithoutWaitingForThePlacement()
    {
        var module = JSInterop.SetupModule(MODULE);
        var placing = module.SetupVoid("placeCalendar", _ => true);
        var cut = RenderDateInput();

        CalendarButton(cut).Click();

        cut.WaitForAssertion(() => module.Invocations["placeCalendar"].Should().HaveCount(1));
        var argument = module.Invocations["placeCalendar"][0].Arguments.Should().ContainSingle().Subject;
        _references.NameOf(argument).Should().Be(WRAPPER);
        ElementReferenceNames.FocusCalls(JSInterop).Should().Be(1, "the day doesn't wait for the script, which loads at the first opening");
        _references.LastFocused(JSInterop).Should().Be(SELECTED);
        ElementReferenceNames.PreventedScroll(JSInterop).Should().BeTrue(
            "until the script places it, the calendar sits where a container may clip it, and a day that scrolled into view would scroll that container");

        placing.SetVoidResult();
        cut.Render();

        module.Invocations["placeCalendar"].Should().HaveCount(1, "a calendar is placed once each time it opens");
        ElementReferenceNames.FocusCalls(JSInterop).Should().Be(1, "the placed calendar keeps the day's focus");
    }

    [Fact]
    public void MovingTheDayInAPlacedCalendar_LetsTheBrowserScrollTheDayIntoView()
    {
        JSInterop.SetupModule(MODULE);
        var cut = RenderDateInput();

        CalendarButton(cut).Click();
        cut.WaitForAssertion(() => ElementReferenceNames.FocusCalls(JSInterop).Should().Be(1));

        Day(cut, SELECTED).KeyDown(Key.Right);

        cut.WaitForAssertion(() => ElementReferenceNames.FocusCalls(JSInterop).Should().Be(2));
        _references.LastFocused(JSInterop).Should().Be(NEXT_DAY);
        ElementReferenceNames.PreventedScroll(JSInterop).Should().BeFalse("a calendar cut to its room scrolls inside to show the day");
    }

    [Fact]
    public void Closing_ReleasesIt_AndOpeningAgainPlacesItAgain()
    {
        var module = JSInterop.SetupModule(MODULE);
        var cut = RenderDateInput();

        CalendarButton(cut).Click();
        cut.WaitForAssertion(() => module.Invocations["placeCalendar"].Should().HaveCount(1));
        module.Invocations["releaseCalendar"].Should().BeEmpty();

        Day(cut, SELECTED).KeyDown(Key.Escape);

        cut.WaitForAssertion(() => module.Invocations["releaseCalendar"].Should().HaveCount(1, "a closed calendar stops following its field"));
        _references.NameOf(module.Invocations["releaseCalendar"][0].Arguments[0]).Should().Be(WRAPPER);

        CalendarButton(cut).Click();

        cut.WaitForAssertion(() => module.Invocations["placeCalendar"].Should().HaveCount(2, "each opening is placed"));
    }

    // Both cleanups find their elements by reference. Once the render batch that removes the field reaches the browser,
    // a call finds nothing, so disposal sends both before it awaits either: the window's scroll and resize listeners
    // that keep the calendar beside its field must not stay behind.
    [Fact]
    public async Task DisposedWhileOpen_SendsTheReleaseBeforeAwaitingAnything()
    {
        var module = JSInterop.SetupModule(MODULE);
        var release = module.SetupVoid("releaseCalendar", _ => true);
        var keys = module.SetupVoid("disposeCalendarKeys", _ => true);
        var cut = RenderDateInput();

        CalendarButton(cut).Click();
        cut.WaitForAssertion(() => module.Invocations["initializeCalendarKeys"].Should().HaveCount(1));
        module.Invocations["placeCalendar"].Should().HaveCount(1);

        var disposing = DisposeComponentsAsync();

        module.Invocations["releaseCalendar"].Should().HaveCount(1, "the calendar stops following its field before anything is awaited");
        module.Invocations["disposeCalendarKeys"].Should().HaveCount(1);

        release.SetVoidResult();
        keys.SetVoidResult();
        await disposing;
    }

    [Fact]
    public void FailingPlacement_LeavesTheCalendarPlacedByItsClasses_FocusesTheDay_AndIsLogged()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var module = JSInterop.SetupModule(MODULE);
        module.SetupVoid("placeCalendar", _ => true).SetException(new JSException("the script failed"));
        var cut = RenderDateInput();

        CalendarButton(cut).Click();

        cut.WaitForAssertion(() => ElementReferenceNames.FocusCalls(JSInterop).Should().Be(2));
        _references.LastFocused(JSInterop).Should().Be(SELECTED, "the day takes focus without the script");
        ElementReferenceNames.PreventedScroll(JSInterop, 0).Should().BeTrue("the day took focus before the placement failed");
        ElementReferenceNames.PreventedScroll(JSInterop).Should().BeFalse(
            "without the script the day takes focus again, and the container that clips the calendar scrolls it into view, as before the script placed calendars");
        module.Invocations["placeCalendar"].Should().HaveCount(1);
        cut.Find(DIALOG).ClassList.Should().Contain("absolute", "without the script the classes place the calendar below its field");
        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("clip"),
            "the warning says the calendar may be clipped");

        Day(cut, SELECTED).KeyDown(Key.Escape);
        module.Invocations["releaseCalendar"].Should().BeEmpty("nothing was placed");

        CalendarButton(cut).Click();

        cut.WaitForAssertion(() => module.Invocations["placeCalendar"].Should().HaveCount(2, "a failure is not remembered"));
    }

    private IRenderedComponent<MaviInputDate<DateTime?>> RenderDateInput()
    {
        var cut = Render<MaviInputDate<DateTime?>>(p => p
            .Bind(x => x.Value, _value, v => _value = v)
            .Add(x => x.FormatCulture, EnGb));
        _references = ElementReferenceNames.Track(cut);
        return cut;
    }

    // The button with the calendar icon, found by its icon so the lookup doesn't depend on its name.
    private static AngleSharp.Dom.IElement CalendarButton(IRenderedComponent<MaviInputDate<DateTime?>> cut) =>
        cut.FindAll("button").Single(button => button.QuerySelector("[data-icon='CalendarDays']") != null);

    private static AngleSharp.Dom.IElement Day(IRenderedComponent<MaviInputDate<DateTime?>> cut, string name) =>
        cut.Find($"{DIALOG} [role=gridcell] button[aria-label='{name}']");
}
