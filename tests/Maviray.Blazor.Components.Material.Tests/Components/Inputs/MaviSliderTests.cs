using Maviray.Blazor.Components.Core.Enums;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

public class MaviSliderTests : ComponentTestBase
{
    public MaviSliderTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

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
        classes.Should().Contain("slider-thumb-large").And.Contain("slider-thumb-success");
    }

    [Fact]
    public void HasNoSliderValueChanged()
    {
        typeof(MaviSlider).GetProperty("SliderValueChanged").Should().BeNull();
    }
}
