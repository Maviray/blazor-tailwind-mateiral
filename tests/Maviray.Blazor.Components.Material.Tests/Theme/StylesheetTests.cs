using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Theme;

public class StylesheetTests
{
    [Fact]
    public void FocusVisible_DrawsTwoPixelOutline()
    {
        var css = LibraryStylesheet.Minified();

        css.Should().Contain(":focus-visible");
        css.Should().Contain("outline:2px solid var(--mavi-focus-color,var(--mavi-focus-default))");
        css.Should().Contain("outline-offset:2px");
    }

    [Fact]
    public void FocusDefault_IsPrimaryTen_AndTheGlobalRuleFallsBackToIt()
    {
        var css = LibraryStylesheet.Minified();

        css.Should().Contain("--mavi-focus-default:var(--theme-primary-ten)");
        css.Should().Contain("var(--mavi-focus-color,var(--mavi-focus-default))");
    }

    [Fact]
    public void ReducedMotion_StopsNonEssentialAnimation()
    {
        var css = LibraryStylesheet.Minified();

        css.Should().Contain("prefers-reduced-motion:reduce");
        css.Should().Contain("[data-mavi-motion=essential]");
    }

    [Fact]
    public void OpenDialog_LocksBodyScroll()
    {
        var css = LibraryStylesheet.Minified();

        css.Should().Contain("body:has(dialog[open])");
        css.Should().Contain("body:has(dialog[open]){overflow:hidden}");
    }

    [Theory]
    [InlineData("backdrop:bg-(--color-black)/30")]
    [InlineData("backdrop:bg-(--color-white)/70")]
    [InlineData("backdrop:bg-transparent")]
    public void DialogBackdropClasses_AreGenerated(string className) =>
        LibraryStylesheet.Minified().Should().Contain(LibraryStylesheet.ClassSelector(className) + "::backdrop");

    [Fact]
    public void FontUi_IsInter() => LibraryStylesheet.Theme().Should().Contain("--font-ui: \"Inter\"");

    [Fact]
    public void RoleClasses_AreGenerated()
    {
        var css = LibraryStylesheet.Minified();

        foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
        {
            var classes = ThemeRoleClasses.For(scheme);
            var values = new[]
            {
                classes.Fill, classes.FillBorder, classes.FillHover, classes.OnFill, classes.Text, classes.Stroke, classes.TextBg,
                classes.Border, classes.Tonal, classes.TonalBorder, classes.TonalDivide, classes.TonalHover, classes.OnTonal
            };
            foreach (var value in values)
                css.Should().Contain(LibraryStylesheet.ClassSelector(value), $"{scheme} uses {value}");
        }
    }

    [Fact]
    public void RoleTokens_AreDefinedInStylesheet()
    {
        var css = LibraryStylesheet.Minified();

        foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
        {
            var role = scheme.ToString().ToLowerInvariant();
            var tokens = new[]
            {
                $"--theme-{role}-fill:", $"--theme-{role}-fill-hover:", $"--theme-on-{role}:",
                $"--theme-{role}-text:", $"--theme-{role}-tonal:", $"--theme-on-{role}-tonal:"
            };
            foreach (var token in tokens)
                css.Should().Contain(token);
        }
    }
}
