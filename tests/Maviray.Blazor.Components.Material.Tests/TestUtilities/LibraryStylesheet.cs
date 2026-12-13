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

    /// <summary>
    ///     The style rules of the built stylesheet whose declarations contain <paramref name="declaration" />, with
    ///     the at-rules around each, outermost first, such as <c>@layer base</c>.
    /// </summary>
    public static IReadOnlyList<(string Selector, string Declarations, IReadOnlyList<string> AtRules)> RulesDeclaring(string declaration)
    {
        var css = Minified();
        var rules = new List<(string, string, IReadOnlyList<string>)>();
        var open = new Stack<(string Prelude, int BodyStart, bool HasBlocks)>();
        var preludeStart = 0;

        for (var i = 0; i < css.Length; i++)
        {
            switch (css[i])
            {
                case '"' or '\'':
                    // A brace inside a string, such as a data URL's, is not a block.
                    var stringEnd = css.IndexOf(css[i], i + 1);
                    i = stringEnd < 0 ? css.Length : stringEnd;
                    break;
                case ';':
                    preludeStart = i + 1;
                    break;
                case '{':
                    if (open.TryPop(out var parent))
                        open.Push(parent with { HasBlocks = true });

                    open.Push((css[preludeStart..i].Trim(), i + 1, false));
                    preludeStart = i + 1;
                    break;
                case '}':
                    var block = open.Pop();
                    var body = css[block.BodyStart..i];

                    if (!block.HasBlocks && !block.Prelude.StartsWith('@') && body.Contains(declaration))
                        rules.Add((block.Prelude, body, open.Reverse().Select(b => b.Prelude).ToList()));

                    preludeStart = i + 1;
                    break;
            }
        }

        return rules;
    }

    private static string Read(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", fileName));
}
