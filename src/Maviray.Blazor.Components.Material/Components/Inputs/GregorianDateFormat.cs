using System.Globalization;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     The date format of a culture in the Gregorian calendar, in the culture's language. The date picker's grid is
///     Gregorian, and the date field writes and reads its text with the same format, so the two agree. Worked out once
///     per culture.
/// </summary>
internal sealed class GregorianDateFormat
{
    private CultureInfo? _culture;
    private DateTimeFormatInfo? _format;

    public DateTimeFormatInfo For(CultureInfo culture)
    {
        if (_format is null || !ReferenceEquals(culture, _culture))
        {
            _culture = culture;
            _format = Create(culture);
        }

        return _format;
    }

    // A culture whose default calendar isn't Gregorian (ar-SA, th-TH, fa-IR) would name dates in that calendar, and
    // its range can end before the Gregorian one (Um Al-Qura ends in 2077). Its own Gregorian calendar keeps the
    // names localized; a culture without one falls back to the invariant format.
    private static DateTimeFormatInfo Create(CultureInfo culture)
    {
        if (culture.DateTimeFormat.Calendar is GregorianCalendar)
            return culture.DateTimeFormat;

        var gregorian = culture.OptionalCalendars
            .OfType<GregorianCalendar>()
            .OrderBy(calendar => calendar.CalendarType == GregorianCalendarTypes.Localized ? 0 : 1)
            .FirstOrDefault();

        if (gregorian is null)
            return CultureInfo.InvariantCulture.DateTimeFormat;

        var format = (DateTimeFormatInfo)culture.DateTimeFormat.Clone();
        format.Calendar = gregorian;

        return format;
    }
}
