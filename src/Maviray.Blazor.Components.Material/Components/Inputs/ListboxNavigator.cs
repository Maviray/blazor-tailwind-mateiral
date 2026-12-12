using System.Text;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     The active option of a combobox's listbox, or the focused item of a menu, kept apart from the markup so the
///     comboboxes and the menus share it. The arrows stop at both ends, or wrap around when <see cref="Wraps" /> is
///     set, and skip disabled options; typed characters within half a second of each other build one search, as in a
///     native select. A combobox renders <see cref="ActiveIndex" /> as its <c>aria-activedescendant</c>; a menu
///     focuses that item.
/// </summary>
internal sealed class ListboxNavigator(TimeProvider timeProvider)
{
    private static readonly TimeSpan TypeAheadWindow = TimeSpan.FromMilliseconds(500);

    private readonly StringBuilder _typed = new();
    private int _count;
    private Func<int, bool>? _isDisabled;
    private long _lastTypedAt;

    /// <summary>
    ///     Whether the moves wrap around: from the last option to the first and back. A menu wraps; a listbox
    ///     stops at both ends.
    /// </summary>
    public bool Wraps { get; init; }

    /// <summary>The index of the active option, or -1 when no option is active.</summary>
    public int ActiveIndex { get; private set; } = -1;

    /// <summary>
    ///     Starts over with a list of <paramref name="count" /> options and makes <paramref name="activeIndex" />
    ///     active, or none when it is out of range or disabled. Clears the typed text.
    /// </summary>
    public void Reset(int count, int activeIndex, Func<int, bool>? isDisabled = null)
    {
        _count = Math.Max(count, 0);
        _isDisabled = isDisabled;
        _typed.Clear();
        ActiveIndex = IsEnabled(activeIndex) ? activeIndex : -1;
    }

    /// <summary>
    ///     Activates the next enabled option, or the first one when none is active. Stops at the last, or wraps to
    ///     the first when <see cref="Wraps" /> is set.
    /// </summary>
    public void MoveNext()
    {
        var next = FindEnabled(ActiveIndex + 1, 1);

        MoveTo(next < 0 && Wraps ? FindEnabled(0, 1) : next);
    }

    /// <summary>
    ///     Activates the previous enabled option, or the last one when none is active. Stops at the first, or wraps
    ///     to the last when <see cref="Wraps" /> is set.
    /// </summary>
    public void MovePrevious()
    {
        var previous = FindEnabled(ActiveIndex < 0 ? _count - 1 : ActiveIndex - 1, -1);

        MoveTo(previous < 0 && Wraps ? FindEnabled(_count - 1, -1) : previous);
    }

    /// <summary>Activates the first enabled option.</summary>
    public void MoveFirst() => MoveTo(FindEnabled(0, 1));

    /// <summary>Activates the last enabled option.</summary>
    public void MoveLast() => MoveTo(FindEnabled(_count - 1, -1));

    /// <summary>
    ///     Adds <paramref name="character" /> to the typed text, which starts over after half a second without
    ///     typing, and activates the next option whose label starts with it, ignoring case. The search starts
    ///     after the active option and wraps around. Repeating one character steps through the options that
    ///     start with it. When nothing matches, the typed text is cleared, the active option stays, and false is returned.
    /// </summary>
    public bool TypeAhead(char character, IReadOnlyList<string> labels)
    {
        var now = timeProvider.GetTimestamp();

        if (_typed.Length > 0 && timeProvider.GetElapsedTime(_lastTypedAt, now) >= TypeAheadWindow)
        {
            _typed.Clear();
        }

        _lastTypedAt = now;
        _typed.Append(character);

        var match = FindByPrefix(_typed.ToString(), labels);

        // A search that finds nothing starts over with just this character, so repeating one character still
        // steps through its matches and a typo doesn't spoil what is typed next.
        if (match < 0 && _typed.Length > 1)
        {
            _typed.Clear().Append(character);
            match = FindByPrefix(_typed.ToString(), labels);
        }

        if (match < 0)
        {
            _typed.Clear();
            return false;
        }

        ActiveIndex = match;
        return true;
    }

    /// <summary>
    ///     Keeps the active option inside a list that now has <paramref name="count" /> options: an index past
    ///     the end moves to the last option, and none is active in an empty list.
    /// </summary>
    public void Clamp(int count)
    {
        _count = Math.Max(count, 0);

        if (ActiveIndex >= _count)
        {
            ActiveIndex = _count - 1;
        }

        if (ActiveIndex >= 0 && !IsEnabled(ActiveIndex))
        {
            var previous = FindEnabled(ActiveIndex, -1);
            ActiveIndex = previous >= 0 ? previous : FindEnabled(ActiveIndex, 1);
        }
    }

    private void MoveTo(int index)
    {
        if (index >= 0)
        {
            ActiveIndex = index;
        }
    }

    private bool IsEnabled(int index) => index >= 0 && index < _count && _isDisabled?.Invoke(index) != true;

    // The first enabled index from start in the given direction, or -1.
    private int FindEnabled(int start, int step)
    {
        for (var index = start; index >= 0 && index < _count; index += step)
        {
            if (IsEnabled(index))
            {
                return index;
            }
        }

        return -1;
    }

    // The first enabled option after the active one, wrapping around, whose label starts with prefix; or -1.
    private int FindByPrefix(string prefix, IReadOnlyList<string> labels)
    {
        var count = Math.Min(_count, labels.Count);

        for (var offset = 1; offset <= count; offset++)
        {
            var index = (ActiveIndex + offset) % count;

            if (IsEnabled(index) && labels[index].StartsWith(prefix, StringComparison.CurrentCultureIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }
}
