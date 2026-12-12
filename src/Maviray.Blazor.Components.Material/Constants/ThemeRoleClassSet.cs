namespace Maviray.Blazor.Components.Material.Constants;

/// <summary>The literal Tailwind classes of one color role, in the forms components need.</summary>
internal sealed record ThemeRoleClassSet
{
    public required string RoleName { get; init; }
    public required string Fill { get; init; }
    public required string FillBorder { get; init; }
    public required string FillHover { get; init; }
    public required string OnFill { get; init; }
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
