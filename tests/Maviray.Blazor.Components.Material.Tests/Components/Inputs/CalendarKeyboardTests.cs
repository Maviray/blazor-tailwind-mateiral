namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The date maths of the date picker's keys (WAI-ARIA APG date picker dialog), apart from the markup: the arrows
///     move by a day or a week, Home and End to the edges of the week, the page keys by a month, or a year with Shift.
/// </summary>
public class CalendarKeyboardTests
{
    // Friday 11 December 2026.
    private static readonly DateTime Friday = new(2026, 12, 11);

    [Theory]
    [InlineData("ArrowLeft", 2026, 12, 10)]
    [InlineData("ArrowRight", 2026, 12, 12)]
    [InlineData("ArrowUp", 2026, 12, 4)]
    [InlineData("ArrowDown", 2026, 12, 18)]
    public void ArrowKeys_MoveByDayAndWeek(string key, int year, int month, int day)
    {
        CalendarKeyboard.Move(Friday, key, false, DayOfWeek.Monday).Should().Be(new DateTime(year, month, day));
    }

    [Fact]
    public void ArrowKeys_CrossMonthAndYearEnds()
    {
        CalendarKeyboard.Move(new DateTime(2026, 12, 31), "ArrowRight", false, DayOfWeek.Monday).Should().Be(new DateTime(2027, 1, 1));
        CalendarKeyboard.Move(new DateTime(2027, 1, 3), "ArrowUp", false, DayOfWeek.Monday).Should().Be(new DateTime(2026, 12, 27));
    }

    [Fact]
    public void HomeEnd_MoveToWeekEdges()
    {
        CalendarKeyboard.Move(Friday, "Home", false, DayOfWeek.Monday).Should().Be(new DateTime(2026, 12, 7));
        CalendarKeyboard.Move(Friday, "End", false, DayOfWeek.Monday).Should().Be(new DateTime(2026, 12, 13));

        var monday = new DateTime(2026, 12, 7);
        CalendarKeyboard.Move(monday, "Home", false, DayOfWeek.Monday).Should().Be(monday, "Monday already starts the week");

        var sunday = new DateTime(2026, 12, 13);
        CalendarKeyboard.Move(sunday, "End", false, DayOfWeek.Monday).Should().Be(sunday, "Sunday already ends the week");
    }

    [Fact]
    public void HomeEnd_FollowTheFirstDayOfWeek()
    {
        CalendarKeyboard.Move(Friday, "Home", false, DayOfWeek.Sunday).Should().Be(new DateTime(2026, 12, 6));
        CalendarKeyboard.Move(Friday, "End", false, DayOfWeek.Sunday).Should().Be(new DateTime(2026, 12, 12));
        CalendarKeyboard.Move(Friday, "Home", false, DayOfWeek.Saturday).Should().Be(new DateTime(2026, 12, 5));
        CalendarKeyboard.Move(Friday, "End", false, DayOfWeek.Saturday).Should().Be(Friday);
    }

    [Fact]
    public void PageKeys_MoveByMonthAndClampDay()
    {
        CalendarKeyboard.Move(Friday, "PageUp", false, DayOfWeek.Monday).Should().Be(new DateTime(2026, 11, 11));
        CalendarKeyboard.Move(Friday, "PageDown", false, DayOfWeek.Monday).Should().Be(new DateTime(2027, 1, 11));

        CalendarKeyboard.Move(new DateTime(2026, 1, 31), "PageDown", false, DayOfWeek.Monday).Should().Be(new DateTime(2026, 2, 28));
        CalendarKeyboard.Move(new DateTime(2026, 3, 31), "PageUp", false, DayOfWeek.Monday).Should().Be(new DateTime(2026, 2, 28));
        CalendarKeyboard.Move(new DateTime(2028, 1, 31), "PageDown", false, DayOfWeek.Monday).Should().Be(new DateTime(2028, 2, 29));
    }

    [Fact]
    public void ShiftPageKeys_MoveByYear()
    {
        CalendarKeyboard.Move(new DateTime(2028, 2, 29), "PageDown", true, DayOfWeek.Monday).Should().Be(new DateTime(2029, 2, 28));
        CalendarKeyboard.Move(new DateTime(2028, 2, 29), "PageUp", true, DayOfWeek.Monday).Should().Be(new DateTime(2027, 2, 28));
        CalendarKeyboard.Move(Friday, "PageUp", true, DayOfWeek.Monday).Should().Be(new DateTime(2025, 12, 11));
        CalendarKeyboard.Move(Friday, "PageDown", true, DayOfWeek.Monday).Should().Be(new DateTime(2027, 12, 11));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("Enter")]
    [InlineData(" ")]
    [InlineData("Escape")]
    [InlineData("Tab")]
    [InlineData("")]
    public void UnknownKey_ReturnsNull(string key)
    {
        CalendarKeyboard.Move(Friday, key, false, DayOfWeek.Monday).Should().BeNull();
        CalendarKeyboard.Move(Friday, key, true, DayOfWeek.Monday).Should().BeNull();
    }

    [Fact]
    public void EndsOfTheCalendar_StayPut()
    {
        CalendarKeyboard.Move(DateTime.MinValue.Date, "ArrowLeft", false, DayOfWeek.Monday).Should().Be(DateTime.MinValue.Date);
        CalendarKeyboard.Move(DateTime.MinValue.Date, "PageUp", true, DayOfWeek.Monday).Should().Be(DateTime.MinValue.Date);
        CalendarKeyboard.Move(DateTime.MaxValue.Date, "ArrowDown", false, DayOfWeek.Monday).Should().Be(DateTime.MaxValue.Date);
        CalendarKeyboard.Move(DateTime.MaxValue.Date, "PageDown", false, DayOfWeek.Monday).Should().Be(DateTime.MaxValue.Date);
    }

    [Fact]
    public void Move_KeepsTheTimeOfDayOut()
    {
        var withTime = new DateTime(2026, 12, 11, 15, 45, 0);

        CalendarKeyboard.Move(withTime, "ArrowRight", false, DayOfWeek.Monday).Should().Be(new DateTime(2026, 12, 12));
    }
}
