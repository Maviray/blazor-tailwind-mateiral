namespace Maviray.Blazor.Components.Material.Components.Menus;

/// <summary>
///     An item of a <see cref="MaviMenuPopup" />. It renders as a link when it has an <see cref="Href" />, and as a
///     button otherwise.
/// </summary>
/// <param name="Text">The text the item shows. Typed letters jump to the next item whose text starts with them.</param>
public sealed record MenuPopupItem(string Text)
{
    /// <summary>The address the item links to. An item without one is a button.</summary>
    public string? Href { get; init; }

    /// <summary>
    ///     Whether following the link loads the whole page. The link gets <c>target="_top"</c>, so Blazor's router
    ///     leaves it to the browser, and Space follows it with a forced load.
    /// </summary>
    public bool RequireFullPageReload { get; init; }

    /// <summary>
    ///     Whether the item is disabled. A disabled item can still be focused with the arrow keys, but choosing it
    ///     does nothing.
    /// </summary>
    public bool Disabled { get; init; }

    /// <summary>The item's tooltip, for example its full text when <see cref="Text" /> is shortened.</summary>
    public string? Title { get; init; }
}
