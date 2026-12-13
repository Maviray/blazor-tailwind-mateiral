using Microsoft.Extensions.Time.Testing;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The comboboxes and the menus share one navigator for their active option: it stops at both ends (a menu's
///     wraps around), skips disabled options, jumps to typed text that it collects for half a second, and stays in
///     range when the list shrinks.
/// </summary>
public class ListboxNavigatorTests
{
    private static readonly string[] Fruits = ["Apple", "Banana", "Blueberry"];

    private readonly FakeTimeProvider _time = new();

    [Fact]
    public void MoveNext_StopsAtLast()
    {
        var navigator = Navigator(count: 3, activeIndex: 1);

        navigator.MoveNext();
        navigator.ActiveIndex.Should().Be(2);

        navigator.MoveNext();
        navigator.ActiveIndex.Should().Be(2);
    }

    [Fact]
    public void MovePrevious_StopsAtFirst()
    {
        var navigator = Navigator(count: 3, activeIndex: 1);

        navigator.MovePrevious();
        navigator.ActiveIndex.Should().Be(0);

        navigator.MovePrevious();
        navigator.ActiveIndex.Should().Be(0);
    }

    [Fact]
    public void WrappingMoves_GoPastTheEnds()
    {
        var navigator = Navigator(count: 3, activeIndex: 2, wraps: true);

        navigator.MoveNext();
        navigator.ActiveIndex.Should().Be(0);

        navigator.MovePrevious();
        navigator.ActiveIndex.Should().Be(2);
    }

    [Fact]
    public void WrappingMoves_SkipDisabledOptions()
    {
        var navigator = Navigator(count: 4, activeIndex: 2, isDisabled: index => index is 0 or 3, wraps: true);

        navigator.MoveNext();
        navigator.ActiveIndex.Should().Be(1, "it wraps past the disabled first and last options");

        navigator.MovePrevious();
        navigator.ActiveIndex.Should().Be(2);
    }

    [Fact]
    public void Moves_WithoutActiveOption_StartAtTheEnds()
    {
        var navigator = Navigator(count: 3, activeIndex: -1);
        navigator.MoveNext();
        navigator.ActiveIndex.Should().Be(0);

        navigator = Navigator(count: 3, activeIndex: -1);
        navigator.MovePrevious();
        navigator.ActiveIndex.Should().Be(2);
    }

    [Fact]
    public void Moves_SkipDisabledOptions()
    {
        // Options 1, 2 and 4 are disabled.
        var navigator = Navigator(count: 5, activeIndex: 0, isDisabled: index => index is 1 or 2 or 4);

        navigator.MoveNext();
        navigator.ActiveIndex.Should().Be(3);

        navigator.MoveNext();
        navigator.ActiveIndex.Should().Be(3, "the only option after it is disabled");

        navigator.MovePrevious();
        navigator.ActiveIndex.Should().Be(0);

        navigator.MoveLast();
        navigator.ActiveIndex.Should().Be(3);

        navigator = Navigator(count: 3, activeIndex: 2, isDisabled: index => index == 0);
        navigator.MoveFirst();
        navigator.ActiveIndex.Should().Be(1);
    }

    [Fact]
    public void Reset_IgnoresAnActiveIndexOutOfRange()
    {
        Navigator(count: 3, activeIndex: 3).ActiveIndex.Should().Be(-1);
        Navigator(count: 0, activeIndex: 0).ActiveIndex.Should().Be(-1);
    }

    [Fact]
    public void TypeAhead_JumpsToNextMatch()
    {
        var navigator = Navigator(count: 3, activeIndex: 1);

        navigator.TypeAhead('b', Fruits).Should().BeTrue();

        navigator.ActiveIndex.Should().Be(2, "the search starts after the active Banana");
    }

    [Fact]
    public void TypeAhead_IgnoresCaseAndWrapsAround()
    {
        var navigator = Navigator(count: 3, activeIndex: 2);

        navigator.TypeAhead('A', Fruits).Should().BeTrue();

        navigator.ActiveIndex.Should().Be(0);
    }

    [Fact]
    public void TypeAhead_BuffersWithinHalfSecond()
    {
        var navigator = Navigator(count: 3, activeIndex: 0);

        navigator.TypeAhead('b', Fruits);
        navigator.ActiveIndex.Should().Be(1);

        _time.Advance(TimeSpan.FromMilliseconds(300));
        navigator.TypeAhead('l', Fruits).Should().BeTrue();
        navigator.ActiveIndex.Should().Be(2, "\"bl\" matches Blueberry");

        _time.Advance(TimeSpan.FromMilliseconds(600));
        navigator.TypeAhead('a', Fruits).Should().BeTrue();
        navigator.ActiveIndex.Should().Be(0, "the buffer was cleared, so \"a\" matches Apple");
    }

    [Fact]
    public void TypeAhead_RepeatedCharacter_CyclesThroughMatches()
    {
        string[] labels = ["Apple", "Banana", "Blueberry", "Cherry"];
        var navigator = Navigator(count: 4, activeIndex: 0);

        navigator.TypeAhead('b', labels);
        navigator.ActiveIndex.Should().Be(1);

        navigator.TypeAhead('b', labels);
        navigator.ActiveIndex.Should().Be(2);

        navigator.TypeAhead('b', labels);
        navigator.ActiveIndex.Should().Be(1);
    }

    [Fact]
    public void TypeAhead_SkipsDisabledOptions()
    {
        var navigator = Navigator(count: 3, activeIndex: 0, isDisabled: index => index == 1);

        navigator.TypeAhead('b', Fruits).Should().BeTrue();

        navigator.ActiveIndex.Should().Be(2);
    }

    [Fact]
    public void TypeAhead_WithoutMatch_KeepsActiveOption()
    {
        var navigator = Navigator(count: 3, activeIndex: 1);

        navigator.TypeAhead('z', Fruits).Should().BeFalse();

        navigator.ActiveIndex.Should().Be(1);
    }

    [Fact]
    public void TypeAhead_FailedSearch_DoesNotPoisonTheBuffer()
    {
        var navigator = Navigator(count: 3, activeIndex: 0);

        navigator.TypeAhead('z', Fruits).Should().BeFalse();

        // Within the half second: a buffer that kept "z" would search for "zb" and find nothing.
        navigator.TypeAhead('b', Fruits).Should().BeTrue();
        navigator.ActiveIndex.Should().Be(1);
    }

    [Fact]
    public void TypeAhead_FailedMultiCharacterSearch_RestartsWithTheLastCharacter()
    {
        var navigator = Navigator(count: 3, activeIndex: 0);

        navigator.TypeAhead('b', Fruits);
        navigator.TypeAhead('x', Fruits).Should().BeFalse();
        navigator.TypeAhead('a', Fruits).Should().BeTrue();

        navigator.ActiveIndex.Should().Be(0, "the search restarted with just the 'a'");
    }

    [Fact]
    public void Clamp_KeepsIndexInRange()
    {
        var navigator = Navigator(count: 5, activeIndex: 4);

        navigator.Clamp(3);
        navigator.ActiveIndex.Should().Be(2);

        navigator.MoveNext();
        navigator.ActiveIndex.Should().Be(2, "the list now ends at index 2");

        navigator.Clamp(5);
        navigator.ActiveIndex.Should().Be(2, "a longer list keeps the active option");

        navigator.Clamp(0);
        navigator.ActiveIndex.Should().Be(-1);
    }

    private ListboxNavigator Navigator(int count, int activeIndex, Func<int, bool>? isDisabled = null, bool wraps = false)
    {
        var navigator = new ListboxNavigator(_time) { Wraps = wraps };
        navigator.Reset(count, activeIndex, isDisabled);
        return navigator;
    }
}
