using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The date input's calendar is a date picker dialog (WAI-ARIA APG): a named calendar button in the tab order
///     opens a modal dialog whose days form a grid with one day in the tab order. The arrows, Home, End and the page
///     keys move that day, Enter and Space select it and close the dialog, Escape closes it, and focus moves into
///     the grid on open and back to the calendar button on close. Today comes from <see cref="TimeProvider" />.
/// </summary>
public class MaviDatePickerTests : ComponentTestBase
{
    private const string DATE_PICKER_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDatePickerJsInterop.js";
    private const string FOCUS = "Blazor._internal.domWrapper.focus";
    private const string DIALOG = "[role=dialog]";
    private const string SELECTED = "Tuesday, 8 December 2026";
    private const string NEXT_DAY = "Wednesday, 9 December 2026";
    private const string TODAY = "Friday, 11 December 2026";

    private static readonly CultureInfo EnGb = new("en-GB");

    // Friday 11 December 2026. The machine's own date differs, so a day marked today came from the provider.
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 9, 30, 0, TimeSpan.Zero));
    private readonly Dictionary<string, string> _referencePlaces = [];
    private DateTime? _value = new DateTime(2026, 12, 8);

    public MaviDatePickerTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(_time);
    }

    [Fact]
    public void CalendarButton_IsInTabOrderAndNamed()
    {
        var cut = RenderDateInput();

        var button = CalendarButton(cut);
        button.GetAttribute("aria-label").Should().Be("Choose date");
        button.GetAttribute("type").Should().Be("button");
        button.HasAttribute("tabindex").Should().BeFalse("the calendar button is in the tab order");
        button.GetAttribute("aria-expanded").Should().Be("false");

        button.Click();

        CalendarButton(cut).GetAttribute("aria-expanded").Should().Be("true");
    }

    [Fact]
    public void Popup_IsModalDialog()
    {
        var cut = Open();

        var dialog = cut.Find(DIALOG);
        dialog.GetAttribute("aria-modal").Should().Be("true");
        dialog.GetAttribute("aria-label").Should().Be("Choose date");
    }

    [Fact]
    public void MonthButtons_AreNamed()
    {
        var cut = Open();

        cut.Find($"{DIALOG} button[aria-label='Previous month']").GetAttribute("type").Should().Be("button");
        cut.Find($"{DIALOG} button[aria-label='Next month']").GetAttribute("type").Should().Be("button");
        Heading(cut).Should().Be("December 2026");

        cut.Find("button[aria-label='Next month']").Click();
        Heading(cut).Should().Be("January 2027");

        cut.Find("button[aria-label='Previous month']").Click();
        cut.Find("button[aria-label='Previous month']").Click();
        Heading(cut).Should().Be("November 2026");
    }

    [Fact]
    public void MonthYearHeading_IsPoliteLiveRegion()
    {
        var cut = Open();

        var heading = cut.Find($"{DIALOG} [aria-live]");
        heading.GetAttribute("aria-live").Should().Be("polite");
        heading.TextContent.Trim().Should().Be("December 2026");
        cut.Find($"{DIALOG} [role=grid]").GetAttribute("aria-labelledby").Should().Be(heading.Id);
    }

    [Fact]
    public void MonthYearSelects_HaveLabels()
    {
        var cut = Open();

        cut.FindAll($"{DIALOG} select[aria-label='Month']").Should().ContainSingle();
        cut.FindAll($"{DIALOG} select[aria-label='Year']").Should().ContainSingle();
    }

    [Fact]
    public void MonthYearSelects_UseTheFieldOutlineAndTheGlobalFocusOutline()
    {
        var cut = Open();

        var selects = cut.FindAll($"{DIALOG} select");
        selects.Should().HaveCount(2);

        foreach (var select in selects)
        {
            // The light-one border is near-invisible; boundaries need 3:1. Focus is the global :focus-visible outline,
            // and focus:ring-0 keeps the forms plugin's blue ring from drawing beside it (a clicked select is :focus only).
            select.ClassList.Should().Contain("border-(--theme-default-eight)")
                .And.NotContain(["focus:outline-none", "border-(--theme-light-one)"]);
            select.ClassList.Where(c => c.StartsWith("focus:ring")).Should().Equal("focus:ring-0");
        }

        LibraryStylesheet.Minified().Should().Contain(LibraryStylesheet.ClassSelector("focus:ring-0"));
    }

    [Fact]
    public void MonthSelect_ShowsTheChosenMonth_AndKeepsOneDayInTabOrder()
    {
        var cut = Open();

        cut.Find($"{DIALOG} select[aria-label='Month']").Change("2");

        Heading(cut).Should().Be("February 2026");
        TabbableDays(cut).Should().ContainSingle().Which.GetAttribute("aria-label").Should().Be("Sunday, 8 February 2026");

        cut.Find($"{DIALOG} select[aria-label='Year']").Change("2028");

        Heading(cut).Should().Be("February 2028");
        TabbableDays(cut).Should().ContainSingle().Which.GetAttribute("aria-label").Should().Be("Tuesday, 8 February 2028");
    }

    [Fact]
    public void Days_FormAGridWithFullDateNames()
    {
        using var culture = new CultureScope("en-GB", "en-GB");
        var cut = Render<MaviInputDate<DateTime?>>(p => p.Bind(x => x.Value, _value, v => _value = v));
        CalendarButton(cut).Click();

        var grid = cut.Find($"{DIALOG} [role=grid]");
        grid.QuerySelectorAll("[role=row]").Should().HaveCount(7, "a row of column headers and six weeks");

        var headers = grid.QuerySelectorAll("[role=columnheader]");
        headers.Should().HaveCount(7);
        headers[0].GetAttribute("aria-label").Should().Be("Monday", "en-GB weeks start on Monday");

        var cells = grid.QuerySelectorAll("[role=gridcell]");
        cells.Should().HaveCount(42);
        cells.Should().AllSatisfy(cell => cell.QuerySelectorAll("button[type=button]").Should().ContainSingle());

        var day = grid.QuerySelector("[role=gridcell] button[aria-label='Friday, 11 December 2026']");
        day.Should().NotBeNull();
        day!.TextContent.Trim().Should().Be("11");
    }

    [Fact]
    public void SelectedDay_HasAriaSelected()
    {
        var cut = Open();

        // aria-selected belongs to the gridcell: a button can't carry it.
        var selected = cut.FindAll($"{DIALOG} [aria-selected]");
        selected.Should().ContainSingle();
        selected[0].GetAttribute("role").Should().Be("gridcell");
        selected[0].GetAttribute("aria-selected").Should().Be("true");
        selected[0].QuerySelector("button")!.GetAttribute("aria-label").Should().Be(SELECTED);
    }

    [Fact]
    public void Today_HasAriaCurrentDate()
    {
        var cut = Open();

        var current = cut.FindAll($"{DIALOG} [aria-current]");
        current.Should().ContainSingle();
        current[0].GetAttribute("aria-current").Should().Be("date");
        current[0].GetAttribute("aria-label").Should().Be(TODAY);
    }

    [Fact]
    public void OneDay_IsInTabOrder()
    {
        var cut = Open();

        var days = cut.FindAll($"{DIALOG} [role=gridcell] button");
        days.Should().HaveCount(42);
        TabbableDays(cut).Should().ContainSingle().Which.GetAttribute("aria-label").Should().Be(SELECTED);
        days.Count(day => day.GetAttribute("tabindex") == "-1").Should().Be(41);
    }

    [Fact]
    public void Open_FocusesTheSelectedDay()
    {
        var cut = Open();

        ShouldReferTo(JSInterop.VerifyFocusAsyncInvoke().Arguments[0], Day(cut, SELECTED));
    }

    [Fact]
    public void Open_WithoutValue_FocusesToday()
    {
        _value = null;
        var cut = Open();

        TabbableDays(cut).Should().ContainSingle().Which.GetAttribute("aria-label").Should().Be(TODAY);
        ShouldReferTo(JSInterop.VerifyFocusAsyncInvoke().Arguments[0], Day(cut, TODAY));
    }

    [Fact]
    public void ArrowRight_MovesFocusToNextDay()
    {
        var cut = Open();

        Day(cut, SELECTED).KeyDown(Key.Right);

        var focus = JSInterop.VerifyFocusAsyncInvoke(2);
        ShouldReferTo(focus[1].Arguments[0], Day(cut, NEXT_DAY));
        Day(cut, NEXT_DAY).GetAttribute("tabindex").Should().Be("0");
        Day(cut, SELECTED).GetAttribute("tabindex").Should().Be("-1");
        _value.Should().Be(new DateTime(2026, 12, 8), "moving doesn't select");
    }

    [Theory]
    [InlineData("ArrowLeft", false, "Monday, 7 December 2026")]
    [InlineData("ArrowUp", false, "Tuesday, 1 December 2026")]
    [InlineData("ArrowDown", false, "Tuesday, 15 December 2026")]
    [InlineData("Home", false, "Monday, 7 December 2026")]
    [InlineData("End", false, "Sunday, 13 December 2026")]
    [InlineData("PageUp", false, "Sunday, 8 November 2026")]
    [InlineData("PageDown", false, "Friday, 8 January 2027")]
    [InlineData("PageUp", true, "Monday, 8 December 2025")]
    [InlineData("PageDown", true, "Wednesday, 8 December 2027")]
    public void GridKeys_MoveFocusToTheDay(string key, bool shiftKey, string expected)
    {
        var cut = Open();

        Day(cut, SELECTED).KeyDown(new KeyboardEventArgs { Key = key, ShiftKey = shiftKey });

        TabbableDays(cut).Should().ContainSingle().Which.GetAttribute("aria-label").Should().Be(expected);
        ShouldReferTo(LastFocus(), Day(cut, expected));
    }

    [Fact]
    public void KeyIntoAnotherMonth_ShowsThatMonth()
    {
        var cut = Open();

        Day(cut, SELECTED).KeyDown(new KeyboardEventArgs { Key = "PageDown" });
        Heading(cut).Should().Be("January 2027");

        Day(cut, "Friday, 8 January 2027").KeyDown(Key.Up);
        Day(cut, "Friday, 1 January 2027").KeyDown(Key.Left);

        Heading(cut).Should().Be("December 2026");
        ShouldReferTo(LastFocus(), Day(cut, "Thursday, 31 December 2026"));
    }

    [Fact]
    public void GridKeys_StopAtMinAndMax()
    {
        var cut = Open(p => p
            .Add(x => x.Min, new DateTime(2026, 12, 7))
            .Add(x => x.Max, new DateTime(2026, 12, 9)));

        Day(cut, SELECTED).KeyDown(Key.Up);
        TabbableDays(cut).Should().ContainSingle().Which.GetAttribute("aria-label").Should().Be("Monday, 7 December 2026");

        Day(cut, "Monday, 7 December 2026").KeyDown(new KeyboardEventArgs { Key = "PageDown" });
        TabbableDays(cut).Should().ContainSingle().Which.GetAttribute("aria-label").Should().Be(NEXT_DAY);
        Heading(cut).Should().Be("December 2026");
    }

    [Fact]
    public void NextMonthButton_MovesTheTabbableDay_AndLeavesFocusOnTheButton()
    {
        var cut = Open();

        cut.Find("button[aria-label='Next month']").Click();

        TabbableDays(cut).Should().ContainSingle().Which.GetAttribute("aria-label").Should().Be("Friday, 8 January 2027");
        JSInterop.VerifyFocusAsyncInvoke(1);
    }

    [Fact]
    public void Enter_SelectsAndCloses()
    {
        var cut = Open();
        Day(cut, SELECTED).KeyDown(Key.Right);

        // Enter keeps its default: the browser turns it into a click on the focused day button. The grid leaves
        // Enter alone, so that click is the only selection.
        Day(cut, NEXT_DAY).KeyDown(Key.Enter);
        IsOpen(cut).Should().BeTrue("Enter is left to the day button");

        Day(cut, NEXT_DAY).Click();

        _value.Should().Be(new DateTime(2026, 12, 9));
        IsOpen(cut).Should().BeFalse();
        ShouldReferTo(LastFocus(), CalendarButton(cut));
    }

    [Fact]
    public void Space_SelectsAndCloses()
    {
        var cut = Open();
        Day(cut, SELECTED).KeyDown(Key.Right);

        Day(cut, NEXT_DAY).KeyDown(Key.Space);

        _value.Should().Be(new DateTime(2026, 12, 9));
        IsOpen(cut).Should().BeFalse();
        ShouldReferTo(LastFocus(), CalendarButton(cut));
    }

    [Fact]
    public void Escape_ClosesAndFocusesCalendarButton()
    {
        var cut = Open();
        Day(cut, SELECTED).KeyDown(Key.Right);

        Day(cut, NEXT_DAY).KeyDown(Key.Escape);

        IsOpen(cut).Should().BeFalse();
        _value.Should().Be(new DateTime(2026, 12, 8), "Escape closes without a change");
        CalendarButton(cut).GetAttribute("aria-expanded").Should().Be("false");
        ShouldReferTo(LastFocus(), CalendarButton(cut));
    }

    [Fact]
    public void Escape_OnTheMonthSelect_ClosesToo()
    {
        var cut = Open();

        cut.Find($"{DIALOG} select[aria-label='Month']").KeyDown(Key.Escape);

        IsOpen(cut).Should().BeFalse();
        ShouldReferTo(LastFocus(), CalendarButton(cut));
    }

    [Fact]
    public void DayClick_SelectsClosesAndFocusesCalendarButton()
    {
        var cut = Open();

        Day(cut, TODAY).Click();

        _value.Should().Be(new DateTime(2026, 12, 11));
        IsOpen(cut).Should().BeFalse();
        ShouldReferTo(LastFocus(), CalendarButton(cut));
    }

    [Fact]
    public async Task ClickOutside_ClosesWithoutMovingFocus()
    {
        var cut = Open();
        var focusCalls = JSInterop.Invocations[FOCUS].Count;

        await cut.InvokeAsync(cut.Instance.CloseCalendar);

        IsOpen(cut).Should().BeFalse();
        JSInterop.Invocations[FOCUS].Should().HaveCount(focusCalls, "the click put focus where the user clicked");
    }

    [Fact]
    public void Tab_WrapsInsideTheDialog()
    {
        var cut = Open();

        var stops = TabStops(cut.Find(DIALOG));
        stops.Skip(1).SkipLast(1).Select(Name).Should().Equal(
            "Previous month", "Month", "Year", "Next month", SELECTED, "Today", "Clear", "OK");

        // Tab from the last control lands on the closing edge, which sends focus to the first control.
        stops[^1].Focus();
        ShouldReferTo(LastFocus(), cut.Find("button[aria-label='Previous month']"));

        // Shift+Tab from the first control lands on the opening edge, which sends focus to the last control.
        TabStops(cut.Find(DIALOG))[0].Focus();
        ShouldReferTo(LastFocus(), TabStops(cut.Find(DIALOG))[^2]);
    }

    [Theory]
    [InlineData(nameof(MaviInputDate<DateTime?>.Disabled))]
    [InlineData(nameof(MaviInputDate<DateTime?>.Readonly))]
    public void Disabled_IgnoresKeys(string lockingParameter)
    {
        var cut = Open();

        if (lockingParameter == nameof(MaviInputDate<DateTime?>.Disabled))
        {
            cut.Render(p => p.Add(x => x.Disabled, true));
        }
        else
        {
            cut.Render(p => p.Add(x => x.Readonly, true));
        }

        // The open calendar closes, so no grid is left to take keys, and nothing opens it again.
        IsOpen(cut).Should().BeFalse();
        CalendarButton(cut).HasAttribute("disabled").Should().BeTrue();
        cut.Find("input").Click();
        IsOpen(cut).Should().BeFalse();
        _value.Should().Be(new DateTime(2026, 12, 8));
    }

    [Fact]
    public void DayNumbers_UseDefaultNine()
    {
        var cut = Open();

        Day(cut, NEXT_DAY).ClassList.Should().Contain("text-(--theme-default-nine)");
    }

    [Fact]
    public void SelectedDay_UsesFill()
    {
        var cut = Open();
        var primary = ThemeRoleClasses.For(ThemeColorScheme.Primary);

        Day(cut, SELECTED).ClassList.Should().Contain([primary.Fill, primary.OnFill])
            .And.NotContain("text-(--theme-default-nine)");
    }

    [Fact]
    public void Today_HasARingInTheRoleTextColor()
    {
        var cut = Open();
        var primary = ThemeRoleClasses.For(ThemeColorScheme.Primary);

        Day(cut, TODAY).ClassList.Should().Contain(["border-2", primary.Border, "text-(--theme-default-nine)"]);
    }

    [Fact]
    public void OpenPicker_UsesThemeTokensOnly()
    {
        var cut = Open();

        var markup = cut.Find(DIALOG).OuterHtml;
        RoleShadeGuard.ShouldUseRoleTokensOnly(markup);
        markup.Should().NotContainAny("gray-", "blue-", "bg-white", "text-white", "#343C54", "focus:outline-none");
        // The only ring class switches the forms plugin's ring off.
        Regex.Matches(markup, @"focus:ring[^\s""]*").Select(m => m.Value).Distinct()
            .Should().Equal("focus:ring-0");
    }

    [Fact]
    public void InputClick_LeavesTheCalendarToItsButton()
    {
        var cut = RenderDateInput();

        cut.Find("input").Click();

        IsOpen(cut).Should().BeFalse("a click in the field is for typing; the calendar button opens the calendar");
    }

    [Fact]
    public void InputClick_WhileOpen_ClosesWithoutMovingFocus()
    {
        var cut = Open();
        var focusCalls = JSInterop.Invocations[FOCUS].Count;

        cut.Find("input").Click();

        IsOpen(cut).Should().BeFalse();
        JSInterop.Invocations[FOCUS].Should().HaveCount(focusCalls, "the click put focus in the field for typing");
    }

    [Fact]
    public void AppEndIcon_InputClickOpensTheCalendar_AndClosingFocusesTheInput()
    {
        // The app's end icon takes the calendar button's place, so the field itself opens the calendar.
        var cut = RenderDateInput(p => p.Add(x => x.EndIcon, "lni lni-close"));
        cut.FindAll("button[aria-label='Choose date']").Should().BeEmpty();

        cut.Find("input").Click();
        IsOpen(cut).Should().BeTrue();

        Day(cut, SELECTED).KeyDown(Key.Escape);

        IsOpen(cut).Should().BeFalse();
        ShouldReferTo(LastFocus(), cut.Find("input"));
    }

    [Fact]
    public async Task Open_AttachesTheKeyScript_CloseAndDisposeRemoveIt()
    {
        var module = JSInterop.SetupModule(DATE_PICKER_MODULE);
        var cut = RenderDateInput();

        module.Invocations["initializeCalendarKeys"].Should().BeEmpty("a closed calendar costs no interop");

        CalendarButton(cut).Click();
        cut.WaitForAssertion(() => module.Invocations["initializeCalendarKeys"].Should().HaveCount(1));
        module.Invocations["initializeCalendarKeys"][0].Arguments.Should().ContainSingle()
            .Which.Should().BeOfType<ElementReference>();
        ShouldReferTo(module.Invocations["initializeCalendarKeys"][0].Arguments[0], cut.Find(DIALOG));

        Day(cut, SELECTED).KeyDown(Key.Escape);
        cut.WaitForAssertion(() => module.Invocations["disposeCalendarKeys"].Should().HaveCount(1));

        CalendarButton(cut).Click();
        cut.WaitForAssertion(() => module.Invocations["initializeCalendarKeys"].Should().HaveCount(2));

        await DisposeComponentsAsync();

        module.Invocations["disposeCalendarKeys"].Should().HaveCount(2);
    }

    [Fact]
    public async Task FailingScriptImport_ArrowKeysAndEnterStillWork_AndIsLogged()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var runtime = new ImportFailingJsRuntime();
        Services.AddSingleton<IJSRuntime>(runtime);
        var cut = RenderDateInput();

        CalendarButton(cut).Click();
        cut.WaitForAssertion(() => runtime.ImportAttempts.Should().BeGreaterThanOrEqualTo(1));

        Day(cut, SELECTED).KeyDown(Key.Right);
        Day(cut, NEXT_DAY).GetAttribute("tabindex").Should().Be("0", "the arrow keys work without the script");

        Day(cut, NEXT_DAY).KeyDown(Key.Enter);
        Day(cut, NEXT_DAY).Click();

        _value.Should().Be(new DateTime(2026, 12, 9));
        IsOpen(cut).Should().BeFalse();
        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("date"));

        var dispose = async () => await DisposeComponentsAsync();
        await dispose.Should().NotThrowAsync();
    }

    [Fact]
    public async Task FailingKeyScript_IsLogged_AndRetriedOnTheNextOpen()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var module = JSInterop.SetupModule(DATE_PICKER_MODULE);
        module.SetupVoid("initializeCalendarKeys", _ => true).SetException(new JSException("the script failed"));
        var cut = RenderDateInput();

        CalendarButton(cut).Click();
        cut.WaitForAssertion(() => module.Invocations["initializeCalendarKeys"].Should().HaveCount(1));

        Day(cut, SELECTED).KeyDown(Key.Right);
        Day(cut, NEXT_DAY).GetAttribute("tabindex").Should().Be("0", "the keys work without the script");
        module.Invocations["initializeCalendarKeys"].Should().HaveCount(1, "it tries once per opening");

        Day(cut, NEXT_DAY).KeyDown(Key.Escape);
        module.Invocations["disposeCalendarKeys"].Should().BeEmpty("nothing was attached");

        CalendarButton(cut).Click();
        cut.WaitForAssertion(() => module.Invocations["initializeCalendarKeys"].Should().HaveCount(2, "a failure is not remembered"));
        logs.Entries.Count(entry => entry.Level == LogLevel.Warning).Should().BeGreaterThanOrEqualTo(2);

        var dispose = async () => await DisposeComponentsAsync();
        await dispose.Should().NotThrowAsync();
    }


    [Fact]
    public void CultureWithAnotherDefaultCalendar_RendersDatesThatCalendarCantHold()
    {
        // ar-SA formats with the Um Al-Qura calendar by default, which ends in November 2077.
        using var culture = new CultureScope("ar-SA", "ar-SA");

        var cut = RenderPicker(new DateTime(2078, 3, 15));

        cut.Find($"{DIALOG} select[aria-label='Year']").GetAttribute("value").Should().Be("2078");
        cut.Find($"{DIALOG} [aria-live]").TextContent.Should().Contain("2078");
        PickerDay(cut, 15).GetAttribute("aria-label").Should().Contain("2078");
    }

    [Theory]
    [InlineData("th-TH")] // Thai Buddhist calendar by default: 2026 is 2569.
    [InlineData("fa-IR")] // Persian calendar by default: 11 December 2026 is 20 Azar 1405.
    public void CultureWithAnotherDefaultCalendar_NamesTheDaysTheGridShows(string cultureName)
    {
        using var culture = new CultureScope(cultureName, cultureName);

        var cut = RenderPicker(new DateTime(2026, 12, 8));

        var december = cut.Find($"{DIALOG} select[aria-label='Month'] option[value='12']").TextContent.Trim();
        cut.Find($"{DIALOG} select[aria-label='Year']").GetAttribute("value").Should().Be("2026");

        var name = PickerDay(cut, 11).GetAttribute("aria-label");
        name.Should().Contain("2026").And.Contain("11").And.Contain(december, "the name uses the month the select shows");
        name.Should().NotContain("December", "the names stay in the culture's language");

        var heading = cut.Find($"{DIALOG} [aria-live]").TextContent.Trim();
        heading.Should().Contain("2026").And.Contain(december);
    }

    [Theory]
    [InlineData("Thursday, 10 December 2026", "2026-12-10")]
    [InlineData("Today", "2026-12-11")]
    [InlineData("Clear", null)]
    public void Picker_RaisesValueChanged_AndLeavesItsValueParameterAlone(string button, string? expected)
    {
        DateTime? raised = new DateTime(1999, 1, 1);
        var cut = Render<MaviDatePicker>(p => p
            .Add(x => x.Value, new DateTime(2026, 12, 8))
            .Add(x => x.ValueChanged, value => raised = value)
            .Add(x => x.Culture, EnGb)
            .Add(x => x.IsOpen, true));

        cut.FindAll($"{DIALOG} button").Single(element => Name(element) == button).Click();

        raised.Should().Be(expected is null ? null : DateTime.Parse(expected, CultureInfo.InvariantCulture));
        cut.Instance.Value.Should().Be(new DateTime(2026, 12, 8), "the parent owns Value; it didn't pass a new one");
    }

    private IRenderedComponent<MaviInputDate<DateTime?>> RenderDateInput(
        Action<ComponentParameterCollectionBuilder<MaviInputDate<DateTime?>>>? configure = null)
    {
        var cut = Render<MaviInputDate<DateTime?>>(p =>
        {
            p.Bind(x => x.Value, _value, v => _value = v)
                .Add(x => x.FormatCulture, EnGb);
            configure?.Invoke(p);
        });
        NoteReferencePlaces(cut);
        cut.OnMarkupUpdated += (_, _) => NoteReferencePlaces(cut);
        return cut;
    }

    private IRenderedComponent<MaviInputDate<DateTime?>> Open(
        Action<ComponentParameterCollectionBuilder<MaviInputDate<DateTime?>>>? configure = null)
    {
        var cut = RenderDateInput(configure);
        CalendarButton(cut).Click();
        return cut;
    }

    // A picker on its own, open on value, in the current culture.
    private IRenderedComponent<MaviDatePicker> RenderPicker(DateTime value) =>
        Render<MaviDatePicker>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.IsOpen, true));

    // A day of the month shown, found by its number; days of the months around it are disabled.
    private static IElement PickerDay(IRenderedComponent<MaviDatePicker> cut, int day) =>
        cut.FindAll($"{DIALOG} [role=gridcell] button")
            .Single(button => button.TextContent.Trim() == day.ToString(CultureInfo.InvariantCulture) && !button.HasAttribute("disabled"));

    // The button with the calendar icon, found by its icon so the lookup doesn't depend on its name.
    private static IElement CalendarButton(IRenderedComponent<MaviInputDate<DateTime?>> cut) =>
        cut.FindAll("button").Single(button => button.QuerySelector("[data-icon='CalendarDays']") != null);

    private static bool IsOpen(IRenderedComponent<MaviInputDate<DateTime?>> cut) =>
        cut.FindComponent<MaviDatePicker>().Instance.IsOpen;

    private static IElement Day(IRenderedComponent<MaviInputDate<DateTime?>> cut, string name) =>
        cut.Find($"{DIALOG} [role=gridcell] button[aria-label='{name}']");

    private static IEnumerable<IElement> TabbableDays(IRenderedComponent<MaviInputDate<DateTime?>> cut) =>
        cut.FindAll($"{DIALOG} [role=gridcell] button").Where(day => day.GetAttribute("tabindex") == "0");

    private static string Heading(IRenderedComponent<MaviInputDate<DateTime?>> cut) =>
        cut.Find($"{DIALOG} [aria-live]").TextContent.Trim();

    // The dialog's elements that Tab stops on, in order.
    private static List<IElement> TabStops(IElement dialog) =>
        dialog.QuerySelectorAll("button, select, [tabindex]")
            .Where(element => element.GetAttribute("tabindex") != "-1" && !element.HasAttribute("disabled"))
            .ToList();

    private static string Name(IElement element) => element.GetAttribute("aria-label") ?? element.TextContent.Trim();

    private object? LastFocus() => JSInterop.Invocations[FOCUS][^1].Arguments[0];

    // bUnit prints an element's reference id only in the render that inserts the element. Later renders keep the
    // element and its id, as the browser does, but print the id empty. So the tests note where each id first
    // appears, and match a focus call to the element at that place.
    private void NoteReferencePlaces(IRenderedComponent<MaviInputDate<DateTime?>> cut)
    {
        foreach (var element in cut.FindAll("[blazor\\:elementreference]"))
        {
            var id = element.GetAttribute("blazor:elementreference");
            if (!string.IsNullOrEmpty(id))
            {
                _referencePlaces[id] = Place(element);
            }
        }
    }

    // A day button is placed by its cell, since a month change renames the days in place; any other element by its
    // tag and name, or its text when it has no name.
    private static string Place(IElement element)
    {
        if (element.ParentElement?.GetAttribute("role") == "gridcell")
        {
            var days = element.Closest("[role=grid]")!.QuerySelectorAll("[role=gridcell] button").Select(Name).ToList();
            return $"day {days.IndexOf(Name(element))}";
        }

        return $"{element.TagName} {Name(element)}";
    }

    private void ShouldReferTo(object? focused, IElement expected)
    {
        var id = focused.Should().BeOfType<ElementReference>().Subject.Id;
        _referencePlaces.Should().ContainKey(id).WhoseValue.Should().Be(Place(expected), "that element should get the call");
    }
}
