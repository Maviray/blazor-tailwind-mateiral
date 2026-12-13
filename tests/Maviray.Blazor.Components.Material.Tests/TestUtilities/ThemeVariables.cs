using System.Text.RegularExpressions;

namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>Resolves a variable of <c>maviray.material.theme.css</c> to a hex color by following <c>var()</c> chains.</summary>
internal static class ThemeVariables
{
    private const string WHITE_VARIABLE = "--color-white";
    private const string WHITE_HEX = "#FFFFFF";

    /// <summary>
    ///     The variable of the one class in <paramref name="classes" /> of the form <c>{prefix}-(--variable)</c>, such
    ///     as <c>--theme-dark-seven</c> for the prefix <c>bg</c> and the class <c>bg-(--theme-dark-seven)</c>.
    /// </summary>
    public static string InClass(IEnumerable<string> classes, string prefix) =>
        classes.Select(c => Regex.Match(c, $@"^{Regex.Escape(prefix)}-\((--[\w-]+)\)$")).Single(m => m.Success).Groups[1].Value;

    public static string ResolveHex(string variableName)
    {
        var current = variableName;
        for (var depth = 0; depth < 10; depth++)
        {
            if (current == WHITE_VARIABLE)
                return WHITE_HEX;

            var match = Regex.Match(LibraryStylesheet.Theme(), $@"(?m)^\s*{Regex.Escape(current)}\s*:\s*([^;]+);");
            if (!match.Success)
                throw new InvalidOperationException($"{current} is not defined in the theme file.");

            var value = match.Groups[1].Value.Trim();
            if (value.StartsWith('#'))
                return value;

            var reference = Regex.Match(value, @"^var\((--[\w-]+)\)$");
            if (!reference.Success)
                throw new InvalidOperationException($"{current} has the unsupported value '{value}'.");
            current = reference.Groups[1].Value;
        }

        throw new InvalidOperationException($"{variableName} did not resolve to a color.");
    }
}
