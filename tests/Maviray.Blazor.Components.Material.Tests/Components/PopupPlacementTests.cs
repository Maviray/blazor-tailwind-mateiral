using Maviray.Blazor.Components.Material.Components.Interop;

namespace Maviray.Blazor.Components.Material.Tests.Components;

/// <summary>
///     A popup is placed by its script once each time it shows, and released when it goes, so the browser stops
///     following its field on every scroll. A release is sent only for a placement that was sent, and a placement that
///     failed is tried again at the next showing.
/// </summary>
public class PopupPlacementTests
{
    private readonly PopupPlacement _placement = new();
    private readonly List<string> _calls = [];

    [Fact]
    public async Task NotShown_PlacesNothing()
    {
        await _placement.SyncAsync(false, Place(), Release);

        _calls.Should().BeEmpty();
        _placement.IsPlaced.Should().BeFalse();
    }

    [Fact]
    public async Task Shown_PlacesOncePerShowing()
    {
        await _placement.SyncAsync(true, Place(), Release);
        await _placement.SyncAsync(true, Place(), Release);

        _calls.Should().Equal("place");
        _placement.IsPlaced.Should().BeTrue();
    }

    [Fact]
    public async Task Hidden_ReleasesWhatWasPlaced_AndShownAgainPlacesAgain()
    {
        await _placement.SyncAsync(true, Place(), Release);
        await _placement.SyncAsync(false, Place(), Release);
        await _placement.SyncAsync(false, Place(), Release);
        await _placement.SyncAsync(true, Place(), Release);

        _calls.Should().Equal("place", "release", "place");
        _placement.IsPlaced.Should().BeTrue();
    }

    // A script that failed placed nothing, so there is nothing to release. The popup keeps the placement its classes
    // give it, and the next showing tries the script again.
    [Fact]
    public async Task FailedPlacement_IsNotReleased_AndIsTriedAtTheNextShowing()
    {
        await _placement.SyncAsync(true, Place(false), Release);
        await _placement.SyncAsync(true, Place(false), Release);
        _placement.IsPlaced.Should().BeFalse();

        await _placement.SyncAsync(false, Place(false), Release);
        await _placement.SyncAsync(true, Place(false), Release);

        _calls.Should().Equal("place", "place");
        _placement.IsPlaced.Should().BeFalse();
    }

    // On Blazor Server the popup can close while its placement is still on its way. The release is sent at once, and
    // the browser runs it after the placement, so the popup stops following its field.
    [Fact]
    public async Task HiddenWhilePlacing_ReleasesAfterThePlacementWasSent()
    {
        var placing = new TaskCompletionSource<bool>();

        var shown = _placement.SyncAsync(true, Place(placing.Task), Release);
        await _placement.SyncAsync(false, Place(), Release);

        _calls.Should().Equal("place", "release");
        _placement.IsPlaced.Should().BeFalse();

        placing.SetResult(true);
        await shown;

        _placement.IsPlaced.Should().BeFalse("its release was sent");
    }

    // A failure that arrives after the popup closed and showed again belongs to the earlier showing. It must not
    // forget the later placement, which would then never be released.
    [Fact]
    public async Task EarlierPlacementFailingLate_DoesNotForgetALaterOne()
    {
        var firstPlacing = new TaskCompletionSource<bool>();

        var first = _placement.SyncAsync(true, Place(firstPlacing.Task), Release);
        await _placement.SyncAsync(false, Place(), Release);
        await _placement.SyncAsync(true, Place(), Release);

        firstPlacing.SetResult(false);
        await first;
        _placement.IsPlaced.Should().BeTrue("the later placement was sent");

        await _placement.SyncAsync(false, Place(), Release);

        _calls.Should().Equal("place", "release", "place", "release");
    }

    private Func<Task<bool>> Place(bool placed = true) => Place(Task.FromResult(placed));

    private Func<Task<bool>> Place(Task<bool> result) => () =>
    {
        _calls.Add("place");
        return result;
    };

    private Func<Task> Release => () =>
    {
        _calls.Add("release");
        return Task.CompletedTask;
    };
}
