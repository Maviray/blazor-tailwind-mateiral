using System.Globalization;
using Maviray.Blazor.Components.Core.Components;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Constants;
using Microsoft.AspNetCore.Components;

namespace Maviray.Blazor.Components.Material.Components.Spinner;

/// <summary>
///     The parameters and drawing helpers the six spinners share. Each spinner draws its shape in the role's six shade,
///     and its root is a progress bar named by <see cref="AriaLabel" />. Under reduced motion every part keeps moving at
///     a third of its pace, because a frozen spinner looks like a hang.
/// </summary>
public class MaviSpinnerBase : MaviComponentBase
{
    /// <summary>
    ///     On the root: under reduced motion, sets the pace that stretches every duration and delay
    ///     <see cref="Animation" /> writes.
    /// </summary>
    protected const string REDUCED_MOTION_PACE = "motion-reduce:[--mavi-spinner-pace:3]";

    [Parameter]
    public ElementSize ElementSize { get; set; } = ElementSize.Regular;

    [Parameter]
    public ThemeColorScheme ThemeColorScheme { get; set; } = ThemeColorScheme.Default;

    /// <summary>
    ///     Pass double scale value to override the default size of the spinner. Default size is determined by the ElementSize
    ///     parameter. Scale value should be between 0 and 1, where 0.5 means half the default size and 1 means the default
    ///     size. If Scale is set to 0, the default size will be used based on the ElementSize parameter.
    /// </summary>
    [Parameter]
    public double Scale { get; set; }

    /// <summary>The accessible name of the spinner. Default is "Loading".</summary>
    [Parameter]
    public string AriaLabel { get; set; } = "Loading";

    /// <summary>Other attributes, such as <c>data-testid</c>, for the spinner's root element.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    protected double ScaleElement => Scale != 0 && Scale is >= -1 and <= 1
        ? Scale
        : ElementSize switch
        {
            ElementSize.Small => 0.5,
            ElementSize.Large => 1,
            _ => 0.75
        };

    /// <summary>The root's style: the scale of the drawing, then the app's <see cref="MaviComponentBase.Style" />.</summary>
    protected string ScaledRootStyle =>
        $"transform: scale({Invariant(ScaleElement)}); transform-origin: center; {Style}".TrimEnd();

    /// <summary>The role's six shade as the text color, for parts drawn in <c>bg-current</c>.</summary>
    protected string TextColorClass => ThemeColorScheme switch
    {
        ThemeColorScheme.Primary => "text-(--theme-primary-six)",
        ThemeColorScheme.Secondary => "text-(--theme-secondary-six)",
        ThemeColorScheme.Tertiary => "text-(--theme-tertiary-six)",
        ThemeColorScheme.Accent => "text-(--theme-accent-six)",
        ThemeColorScheme.Highlight => "text-(--theme-highlight-six)",
        ThemeColorScheme.Success => "text-(--theme-success-six)",
        ThemeColorScheme.Alert => "text-(--theme-alert-six)",
        ThemeColorScheme.Warning => "text-(--theme-warning-six)",
        ThemeColorScheme.Info => "text-(--theme-info-six)",
        ThemeColorScheme.Dark => "text-(--theme-dark-six)",
        ThemeColorScheme.Light => "text-(--theme-light-six)",
        _ => "text-(--theme-default-six)"
    };

    /// <summary>The role's six shade as the background, for parts that fill themselves.</summary>
    protected string BackgroundColorClass => ThemeColorScheme switch
    {
        ThemeColorScheme.Primary => Tailwind.Theme.Colors.Background.THEME_PRIMARY_SIX_BG,
        ThemeColorScheme.Secondary => Tailwind.Theme.Colors.Background.THEME_SECONDARY_SIX_BG,
        ThemeColorScheme.Tertiary => Tailwind.Theme.Colors.Background.THEME_TERTIARY_SIX_BG,
        ThemeColorScheme.Accent => Tailwind.Theme.Colors.Background.THEME_ACCENT_SIX_BG,
        ThemeColorScheme.Highlight => Tailwind.Theme.Colors.Background.THEME_HIGHLIGHT_SIX_BG,
        ThemeColorScheme.Success => Tailwind.Theme.Colors.Background.THEME_SUCCESS_SIX_BG,
        ThemeColorScheme.Alert => Tailwind.Theme.Colors.Background.THEME_ALERT_SIX_BG,
        ThemeColorScheme.Warning => Tailwind.Theme.Colors.Background.THEME_WARNING_SIX_BG,
        ThemeColorScheme.Info => Tailwind.Theme.Colors.Background.THEME_INFO_SIX_BG,
        ThemeColorScheme.Dark => Tailwind.Theme.Colors.Background.THEME_DARK_SIX_BG,
        ThemeColorScheme.Light => Tailwind.Theme.Colors.Background.THEME_LIGHT_SIX_BG,
        _ => Tailwind.Theme.Colors.Background.THEME_DEFAULT_SIX_BG
    };

    /// <summary>
    ///     The inline style that runs <paramref name="keyframes" /> forever. The duration and delay are in seconds, and
    ///     both stretch with the pace <see cref="REDUCED_MOTION_PACE" /> sets.
    /// </summary>
    protected static string Animation(string keyframes, double duration, string timingFunction, double delay) =>
        $"animation: {keyframes} {Paced(duration)} {timingFunction} {Paced(delay)} infinite;";

    protected static string Invariant(double value) =>
        // 0 is written for -0 as well: "-0s" is valid CSS, but reads as a typo.
        (value == 0 ? 0 : value).ToString("0.#####", CultureInfo.InvariantCulture);

    private static string Paced(double seconds) => $"calc({Invariant(seconds)}s * var(--mavi-spinner-pace, 1))";
}
