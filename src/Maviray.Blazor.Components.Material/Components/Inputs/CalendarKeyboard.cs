namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     The date maths of the date picker's keys (WAI-ARIA APG date picker dialog), kept apart from the markup. The
///     arrows move by a day (left, right) or a week (up, down), Home and End to the first and last day of the week,
///     and PageUp and PageDown by a month, or by a year with Shift. A month or year move keeps the day of the month
///     where it exists and takes the month's last day otherwise, so 31 January plus a month is 28 February.
/// </summary>
internal static class CalendarKeyboard
{
    /// <summary>
    ///     The date <paramref name="key" /> moves to from <paramref name="current" />, without a time of day, or null
    ///     for a key the grid doesn't move with. A move past the first or last day <see cref="DateTime" /> can hold
    ///     stays on <paramref name="current" />.
    /// </summary>
    public static DateTime? Move(DateTime current, string key, bool shiftKey, DayOfWeek firstDayOfWeek)
    {
        var date = current.Date;

        try
        {
            return key switch
            {
                "ArrowLeft" => date.AddDays(-1),
                "ArrowRight" => date.AddDays(1),
                "ArrowUp" => date.AddDays(-7),
                "ArrowDown" => date.AddDays(7),
                "Home" => date.AddDays(-DaysIntoWeek(date, firstDayOfWeek)),
                "End" => date.AddDays(6 - DaysIntoWeek(date, firstDayOfWeek)),
                "PageUp" => shiftKey ? date.AddYears(-1) : date.AddMonths(-1),
                "PageDown" => shiftKey ? date.AddYears(1) : date.AddMonths(1),
                _ => null
            };
        }
        catch (ArgumentOutOfRangeException)
        {
            return date;
        }
    }

    // How many days the week has run before date: 0 on the first day of the week, 6 on the last.
    private static int DaysIntoWeek(DateTime date, DayOfWeek firstDayOfWeek) =>
        ((int)date.DayOfWeek - (int)firstDayOfWeek + 7) % 7;
}
