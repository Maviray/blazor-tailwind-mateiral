using Maviray.Blazor.Components.Core.Enums;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     The classes the three comboboxes, <c>MaviDropdown</c>, <c>MaviMultiSelect</c> and <c>MaviAutoComplete</c>,
///     share for their popup, its scrolling list and its options, all on theme tokens. Each class is written out in full so that
///     Tailwind generates it.
/// </summary>
internal static class ComboboxClasses
{
    /// <summary>
    ///     The popup that holds the list, below the field. The border color is added by the component. The script places
    ///     it from the field where a scrolling container can't clip it, so it transitions only its colors: a transition
    ///     of its position would fly it in from where these classes put it.
    /// </summary>
    public const string POPUP = "absolute left-0 right-0 z-50 mt-1 rounded-md shadow-lg bg-(--color-white) border-2 transition-colors duration-200";

    /// <summary>The scrolling list inside the popup.</summary>
    public const string OPTIONS_CONTAINER = "overflow-y-auto py-1 scrollbar-thin scrollbar-thumb-(--theme-default-seven) scrollbar-track-transparent";

    /// <summary>The padding, cursor and layout every option has. The component adds its own spacing between the two.</summary>
    public const string OPTION = "relative px-3.5 py-2.5 cursor-pointer select-none flex items-center";

    /// <summary>The transition every option has.</summary>
    public const string OPTION_TRANSITION = "transition-colors duration-150";

    /// <summary>An option's text and hover colors while it is not active.</summary>
    public const string OPTION_RESTING_COLORS = "text-(--theme-default-ten) hover:bg-(--theme-default-two)";

    /// <summary>
    ///     The keyboard focus inside the list: a 2px outline in the option's text color, on top of the tonal fill. The
    ///     active option takes it only after a key opened the list or moved the option, the way <c>:focus-visible</c>
    ///     works for focus, so it doesn't run alongside the popup's border for mouse users.
    /// </summary>
    public const string OPTION_ACTIVE_OUTLINE = "outline-2 -outline-offset-2 outline-current";

    /// <summary>A selected option has heavier text, so it doesn't rely on color alone.</summary>
    public const string OPTION_SELECTED_WEIGHT = "font-semibold";

    /// <summary>The row an open list without items shows. It is not an option.</summary>
    public const string EMPTY_TEXT = "px-3.5 py-2.5 select-none text-(--theme-default-nine)";

    /// <summary>The text size of an option and of the empty row.</summary>
    public static string FontSize(ElementSize size) => size switch
    {
        ElementSize.Small => "text-sm",
        ElementSize.Large => "text-lg",
        _ => "text-base"
    };
}
