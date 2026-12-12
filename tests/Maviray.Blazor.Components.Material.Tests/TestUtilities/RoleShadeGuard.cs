using System.Text.RegularExpressions;

namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>Fails when markup colors itself with a numbered role shade instead of a role token.</summary>
internal static class RoleShadeGuard
{
    private static readonly Regex RoleShade = new(@"--theme-(primary|secondary|tertiary|accent|highlight|success|info|warning|alert)-(one|two|three|four|five|six|seven|eight|nine|ten)", RegexOptions.Compiled);

    public static void ShouldUseRoleTokensOnly(string markup)
    {
        var shades = RoleShade.Matches(markup).Select(m => m.Value).Distinct().ToList();

        shades.Should().BeEmpty("components must use the role tokens (fill, on, text, tonal), not numbered shades");
    }
}
