using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Theme;

public class StylesheetTests
{
    [Fact]
    public void FocusVisible_DrawsTwoPixelOutline()
    {
        var css = LibraryStylesheet.Minified();

        css.Should().Contain(":focus-visible");
        css.Should().Contain("outline:2px solid var(--mavi-focus-color,var(--theme-primary-ten))");
        css.Should().Contain("outline-offset:2px");
    }

    [Fact]
    public void ReducedMotion_StopsNonEssentialAnimation()
    {
        var css = LibraryStylesheet.Minified();

        css.Should().Contain("prefers-reduced-motion:reduce");
        css.Should().Contain("[data-mavi-motion=essential]");
    }

    [Fact]
    public void FontUi_IsInter() => LibraryStylesheet.Theme().Should().Contain("--font-ui: \"Inter\"");
}
