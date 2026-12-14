namespace Maviray.Blazor.Components.Material.Components.Interop;

/// <summary>
///     Has a popup placed by its script once each time it shows, and released when it goes. The script places the
///     popup from its field with fixed coordinates, where a scrolling container can't clip it, and follows the field
///     until the release. Call <see cref="SyncAsync" /> after every render.
/// </summary>
internal sealed class PopupPlacement
{
    private bool _triedThisShowing;

    // Counts the placements and releases sent, so a placement that fails late knows whether a later one followed it.
    private int _sent;

    /// <summary>
    ///     True from the moment a placement is sent until its release is sent. An owner's <c>DisposeAsync</c> sends
    ///     the release while this is true, with its other cleanups, before it awaits anything.
    /// </summary>
    public bool IsPlaced { get; private set; }

    /// <summary>
    ///     Places the popup once per showing, and releases it when it is no longer shown.
    /// </summary>
    /// <param name="isShown">Whether the popup is in the markup now.</param>
    /// <param name="place">Sends the placement; false when the script failed, so nothing was placed.</param>
    /// <param name="release">Sends the release.</param>
    public async Task SyncAsync(bool isShown, Func<Task<bool>> place, Func<Task> release)
    {
        if (!isShown)
        {
            _triedThisShowing = false;

            if (IsPlaced)
            {
                IsPlaced = false;
                _sent++;
                await release();
            }

            return;
        }

        if (_triedThisShowing)
            return;

        _triedThisShowing = true;

        // Placed from now on, even while the placement is on its way: the browser runs a release sent meanwhile after
        // it.
        IsPlaced = true;
        var sent = ++_sent;

        if (!await place() && sent == _sent)
        {
            // Nothing was placed, so there is nothing to release.
            IsPlaced = false;
        }
    }
}
