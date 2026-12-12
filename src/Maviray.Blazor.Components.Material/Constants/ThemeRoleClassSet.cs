namespace Maviray.Blazor.Components.Material.Constants;

/// <summary>The literal Tailwind classes of one color role, in the forms components need.</summary>
internal sealed record ThemeRoleClassSet
{
    public required string RoleName { get; init; }
    public required string Fill { get; init; }
    public required string FillBorder { get; init; }
    public required string FillHover { get; init; }
    public required string OnFill { get; init; }

    /// <summary>
    ///     The color of a state mark drawn on the fill, as a background (the switch's thumb) and as a text color (the
    ///     checkbox's tick and dash, drawn in <c>currentColor</c>). A mark is a non-text indicator, which needs 3:1, so
    ///     the roles whose on color is near-black for 4.5:1 text (Warning, Accent, Light) use dark grey (dark-seven);
    ///     the others use their on color.
    /// </summary>
    public required string MarkBg { get; init; }

    /// <inheritdoc cref="MarkBg" />
    public required string MarkText { get; init; }

    public required string Text { get; init; }
    public required string Stroke { get; init; }
    public required string TextBg { get; init; }
    public required string Border { get; init; }
    public required string Tonal { get; init; }
    public required string TonalBorder { get; init; }
    public required string TonalDivide { get; init; }
    public required string TonalHover { get; init; }
    public required string OnTonal { get; init; }
}
