namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>WCAG 2 contrast ratio between two colors given as <c>#RRGGBB</c>.</summary>
internal static class ContrastRatio
{
    public static double Between(string hexA, string hexB)
    {
        var a = Luminance(hexA);
        var b = Luminance(hexB);
        var lighter = Math.Max(a, b);
        var darker = Math.Min(a, b);
        return (lighter + 0.05) / (darker + 0.05);
    }

    /// <summary>WCAG 2 relative luminance of a color given as <c>#RRGGBB</c>: 0 for black, 1 for white.</summary>
    public static double Luminance(string hex)
    {
        var digits = hex.TrimStart('#');
        var red = Channel(Convert.ToInt32(digits[..2], 16));
        var green = Channel(Convert.ToInt32(digits[2..4], 16));
        var blue = Channel(Convert.ToInt32(digits[4..6], 16));
        return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
    }

    private static double Channel(int value)
    {
        var scaled = value / 255.0;
        return scaled <= 0.03928 ? scaled / 12.92 : Math.Pow((scaled + 0.055) / 1.055, 2.4);
    }
}
