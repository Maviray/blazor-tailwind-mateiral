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
    public void Input_DoesNotWriteValueParameter()
    {
        var cut = Render<MaviSlider>(p => p.Add(x => x.Value, 10));

        cut.Find("input[type=range]").Input("30");

        cut.Instance.Value.Should().Be(10);
        cut.Find("input[type=range]").GetAttribute("aria-valuenow").Should().Be("30");
    }

    [Fact]
    public void ParentChangesValue_ReplacesDraggedValue()
    {
        var cut = Render<MaviSlider>(p => p.Add(x => x.Value, 10));
        cut.Find("input[type=range]").Input("30");

        cut.Render(p => p.Add(x => x.Value, 70));

        cut.Find("input[type=range]").GetAttribute("aria-valuenow").Should().Be("70");
    }

    [Fact]
    public void Input_RaisesValueChangedWithNewValue()
    {
        double? received = null;
        var cut = Render<MaviSlider>(p => p
            .Add(x => x.Value, 10)
            .Add(x => x.ValueChanged, v => received = v));

        cut.Find("input[type=range]").Input("30");

        received.Should().Be(30);
    }

    [Fact]
    public void InputUnderGermanCulture_ParsesInvariant()
    {
        using var _ = new CultureScope("de-DE", "de-DE");
        double? received = null;
        var cut = Render<MaviSlider>(p => p
            .Add(x => x.Max, 1)
            .Add(x => x.Step, 0.1)
            .Add(x => x.ValueChanged, v => received = v));

        cut.Find("input[type=range]").Input("0.5");

        received.Should().Be(0.5);
    }

    [Fact]
    public void ValueUnderGermanCulture_RendersInvariant()
    {
        using var _ = new CultureScope("de-DE", "de-DE");

        var cut = Render<MaviSlider>(p => p
            .Add(x => x.Min, 0.5)
            .Add(x => x.Max, 1.5)
            .Add(x => x.Step, 0.1)
            .Add(x => x.Value, 0.5));

        var input = cut.Find("input[type=range]");
        input.GetAttribute("value").Should().Be("0.5");
        input.GetAttribute("aria-valuenow").Should().Be("0.5");
        input.GetAttribute("min").Should().Be("0.5");
        input.GetAttribute("max").Should().Be("1.5");
        input.GetAttribute("step").Should().Be("0.1");
        input.GetAttribute("aria-valuemin").Should().Be("0.5");
        input.GetAttribute("aria-valuemax").Should().Be("1.5");
    }

    // A comma is not a decimal separator in CSS, so "width: 33,3%" would leave the active track without a width.
    [Fact]
    public void ActiveTrackUnderGermanCulture_RendersInvariantWidth()
    {
        using var _ = new CultureScope("de-DE", "de-DE");

        var cut = Render<MaviSlider>(p => p.Add(x => x.Max, 3).Add(x => x.Value, 1));

        cut.Find("div.pointer-events-none > div").GetAttribute("style").Should().MatchRegex(@"^width: 33\.\d+%$");
    }

    [Theory]
    [InlineData(ThemeColorScheme.Default)]
    [InlineData(ThemeColorScheme.Dark)]
    public void InactiveTrack_DefaultAndDark_IsDefaultFive(ThemeColorScheme scheme)
    {
        var cut = Render<MaviSlider>(p => p.Add(x => x.ThemeColorScheme, scheme));

        cut.Find("div.absolute > div.w-full").ClassList.Should().Contain("bg-(--theme-default-five)");
    }

    [Theory]
    [InlineData(ThemeColorScheme.Primary)]
    [InlineData(ThemeColorScheme.Secondary)]
    [InlineData(ThemeColorScheme.Tertiary)]
    [InlineData(ThemeColorScheme.Accent)]
    [InlineData(ThemeColorScheme.Highlight)]
    [InlineData(ThemeColorScheme.Success)]
    [InlineData(ThemeColorScheme.Info)]
    [InlineData(ThemeColorScheme.Warning)]
    [InlineData(ThemeColorScheme.Alert)]
    [InlineData(ThemeColorScheme.Light)]
    public void InactiveTrack_OtherRoles_IsDefaultSeven(ThemeColorScheme scheme)
    {
        var cut = Render<MaviSlider>(p => p.Add(x => x.ThemeColorScheme, scheme));

        cut.Find("div.absolute > div.w-full").ClassList.Should().Contain("bg-(--theme-default-seven)");
    }

    [Theory]
    [InlineData("--theme-default-fill")]
    [InlineData("--theme-dark-fill")]
    public void InactiveTrack_DefaultAndDark_HasThreeToOneAgainstFill(string fill)
    {
        ContrastRatio.Between(ThemeVariables.ResolveHex("--theme-default-five"), ThemeVariables.ResolveHex(fill))
            .Should().BeGreaterThanOrEqualTo(3.0);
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
