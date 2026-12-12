using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

public class MaviSliderTests : ComponentTestBase
{
    public MaviSliderTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public static TheoryData<ThemeColorScheme> Schemes => new(Enum.GetValues<ThemeColorScheme>());

    [Fact]
    public void Label_NamesTheInput()
    {
        var cut = Render<MaviSlider>(p => p.Add(x => x.Id, "vol").Add(x => x.Label, "Volume"));

        cut.Find("label[for=vol]").TextContent.Should().Be("Volume");
        cut.Find("input#vol").GetAttribute("type").Should().Be("range");
    }

    [Fact]
    public void UnmatchedAttributes_ReachTheInput()
    {
        var cut = Render<MaviSlider>(p => p
            .AddUnmatched("aria-describedby", "hint")
            .AddUnmatched("data-test", "x"));

        var input = cut.Find("input[type=range]");
        input.GetAttribute("aria-describedby").Should().Be("hint");
        input.GetAttribute("data-test").Should().Be("x");
    }

    [Fact]
    public void ValueText_SetsAriaValueText()
    {
        var cut = Render<MaviSlider>(p => p
            .Add(x => x.Value, 40)
            .Add(x => x.ValueText, v => $"{v} %"));

        cut.Find("input[type=range]").GetAttribute("aria-valuetext").Should().Be("40 %");
    }

    [Fact]
    public void WithoutValueText_HasNoAriaValueText()
    {
        var cut = Render<MaviSlider>();

        cut.Find("input[type=range]").HasAttribute("aria-valuetext").Should().BeFalse();
    }

    [Fact]
    public void UsesElementSizeAndThemeColorScheme()
    {
        var cut = Render<MaviSlider>(p => p
            .Add(x => x.ElementSize, ElementSize.Large)
            .Add(x => x.ThemeColorScheme, ThemeColorScheme.Success));

        var classes = cut.Find("input[type=range]").ClassName;
        classes.Should().Contain("slider-thumb-large").And.Contain("[--slider-thumb-color:var(--theme-success-fill)]");
    }

    [Fact]
    public void Slider_InactiveTrack_IsDefaultSeven()
    {
        foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
        {
            var cut = Render<MaviSlider>(p => p.Add(x => x.ThemeColorScheme, scheme));

            cut.Find("div.absolute > div.w-full").ClassList.Should().Contain("bg-(--theme-default-seven)");
        }
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void Slider_ActiveTrackAndThumb_UseFill(ThemeColorScheme scheme)
    {
        var roleClasses = ThemeRoleClasses.For(scheme);

        var cut = Render<MaviSlider>(p => p.Add(x => x.ThemeColorScheme, scheme));

        cut.Find("div.pointer-events-none > div").ClassList.Should().Contain(roleClasses.Fill);
        cut.Find("input[type=range]").ClassList.Should().Contain($"[--slider-thumb-color:var(--theme-{roleClasses.RoleName}-fill)]");
    }

    [Fact]
    public void Slider_Stylesheet_ColorsThumbFromTheVariable()
    {
        var css = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src",
            "Maviray.Blazor.Components.Material", "Components", "Inputs", "MaviSlider.razor.css"));

        css.Should().Contain("background: var(--slider-thumb-color)");
        RoleShadeGuard.ShouldUseRoleTokensOnly(css);
    }

    [Fact]
    public void UsesRoleTokensOnly()
    {
        foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
        {
            var cut = Render<MaviSlider>(p => p.Add(x => x.Label, "Volume").Add(x => x.ThemeColorScheme, scheme));

            RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup);
        }
    }

    [Fact]
    public void HasNoSliderValueChanged()
    {
        typeof(MaviSlider).GetProperty("SliderValueChanged").Should().BeNull();
    }
}
