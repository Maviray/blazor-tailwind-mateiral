namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>
///     Reads the library's stylesheets, which the test project copies into <c>Assets/</c> of its output.
/// </summary>
internal static class LibraryStylesheet
{
    private const string ESCAPED_CHARACTERS = ":()[]/.%#,='";

    /// <summary>The built <c>maviray.material.min.css</c>.</summary>
    public static string Minified() => Read("maviray.material.min.css");

    /// <summary>The source <c>maviray.material.theme.css</c>.</summary>
    public static string Theme() => Read("maviray.material.theme.css");

    /// <summary>A CSS class selector for a Tailwind class name, escaped the way Tailwind escapes it.</summary>
    public static string ClassSelector(string className)
    {
        var escaped = new System.Text.StringBuilder(".");
        foreach (var character in className)
        {
            if (ESCAPED_CHARACTERS.Contains(character))
                escaped.Append('\\');
            escaped.Append(character);
        }

        return escaped.ToString();
    }

    private static string Read(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", fileName));
}
