using AngleSharp.Dom;
using Bunit.Rendering;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.Spinner;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Spinner;

/// <summary>
///     The six spinners look and move as they did before 1.0: each draws its own shape in the role's six shade, keeps its
///     size and timing, and scales with <c>ElementSize</c> or <c>Scale</c>. Each is a named progress bar, and keeps
///     moving under reduced motion, three times slower, because a frozen spinner looks like a hang.
/// </summary>
public class SpinnerTests : ComponentTestBase
{
    private const string PACE = "motion-reduce:[--mavi-spinner-pace:3]";

    private static readonly Type[] AllSpinners =
    [
        typeof(MaviSpinner), typeof(MaviSpinnerEqualizer), typeof(MaviSpinnerGrid),
        typeof(MaviSpinnerRoller), typeof(MaviSpinnerStar), typeof(MaviSpinnerStarRotate)
    ];

    public static TheoryData<Type> Spinners => new(AllSpinners);

    // The spinners whose size comes from scaling a fixed drawing; the equalizer sizes its bars instead.
    public static TheoryData<Type> ScaledSpinners => new(AllSpinners.Where(type => type != typeof(MaviSpinnerEqualizer)));

    public static TheoryData<Type, ThemeColorScheme> SpinnersInEveryScheme
    {
        get
        {
            var data = new TheoryData<Type, ThemeColorScheme>();
            foreach (var spinner in AllSpinners)
            foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
                data.Add(spinner, scheme);
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Spinners))]
    public void Spinner_IsNamedProgressbar(Type spinner)
    {
        var unnamed = Root(RenderSpinner(spinner));
        var named = Root(RenderSpinner(spinner, ("AriaLabel", "Saving")));

        unnamed.GetAttribute("role").Should().Be("progressbar");
        unnamed.GetAttribute("aria-label").Should().Be("Loading");
        unnamed.HasAttribute("aria-valuenow").Should().BeFalse("a spinner shows a wait of unknown length");
        named.GetAttribute("aria-label").Should().Be("Saving");
    }

    [Theory]
    [MemberData(nameof(SpinnersInEveryScheme))]
    public void Spinner_DrawsInTheRolesSixShade(Type spinner, ThemeColorScheme scheme)
    {
        var markup = RenderSpinner(spinner, ("ThemeColorScheme", scheme)).Markup;

        markup.Should().Contain($"-(--theme-{scheme.ToString().ToLowerInvariant()}-six)");
    }

    [Theory]
    [MemberData(nameof(Spinners))]
    public void Spinner_DefaultColor_IsTheDefaultRole(Type spinner) =>
        RenderSpinner(spinner).Markup.Should().Contain("-(--theme-default-six)");

    [Theory]
    [MemberData(nameof(ScaledSpinners))]
    public void ScaledSpinner_ScalesWithElementSize_OrScale(Type spinner)
    {
        Root(RenderSpinner(spinner, ("ElementSize", ElementSize.Small))).GetAttribute("style").Should().Contain("transform: scale(0.5)");
        Root(RenderSpinner(spinner)).GetAttribute("style").Should().Contain("transform: scale(0.75)");
        Root(RenderSpinner(spinner, ("ElementSize", ElementSize.Large))).GetAttribute("style").Should().Contain("transform: scale(1)");
        Root(RenderSpinner(spinner, ("Scale", 0.6))).GetAttribute("style").Should().Contain("transform: scale(0.6)");
    }

    [Theory]
    [MemberData(nameof(ScaledSpinners))]
    public void ScaledSpinner_WritesItsScaleInvariantly(Type spinner)
    {
        using var _ = new CultureScope("de-DE", "de-DE");

        Root(RenderSpinner(spinner)).GetAttribute("style").Should().Contain("transform: scale(0.75)");
    }

    [Theory]
    [InlineData(typeof(MaviSpinner), "w-20 h-20")]
    [InlineData(typeof(MaviSpinnerGrid), "w-20 h-20")]
    [InlineData(typeof(MaviSpinnerRoller), "w-20 h-20")]
    [InlineData(typeof(MaviSpinnerStarRotate), "w-20 h-20")]
    [InlineData(typeof(MaviSpinnerStar), "size-12")]
    public void ScaledSpinner_KeepsItsDrawingSize(Type spinner, string size) =>
        Root(RenderSpinner(spinner)).ClassList.Should().Contain(size.Split(' '));

    [Theory]
    [InlineData(typeof(MaviSpinner), 1)]
    [InlineData(typeof(MaviSpinnerEqualizer), 7)]
    [InlineData(typeof(MaviSpinnerGrid), 9)]
    [InlineData(typeof(MaviSpinnerRoller), 8)]
    [InlineData(typeof(MaviSpinnerStar), 8)]
    [InlineData(typeof(MaviSpinnerStarRotate), 12)]
    public void Spinner_KeepsMovingUnderReducedMotion_AtAThirdOfItsPace(Type spinner, int animatedParts)
    {
        var cut = RenderSpinner(spinner);
        var animated = cut.FindAll("[style*='animation:']");

        animated.Should().HaveCount(animatedParts);
        animated.Should().OnlyContain(part => part.GetAttribute("data-mavi-motion") == "essential");
        animated.Should().OnlyContain(part => part.GetAttribute("style")!.Contains("var(--mavi-spinner-pace, 1)"));
        Root(cut).ClassList.Should().Contain(PACE);
    }

    [Fact]
    public void Spinner_TurnsItsRingOfTwelveDots()
    {
        var cut = RenderSpinner(typeof(MaviSpinner));

        Animations(cut).Should().Equal("mavi-swing-rotate calc(1.35s * var(--mavi-spinner-pace, 1)) linear calc(0s * var(--mavi-spinner-pace, 1)) infinite");
        cut.FindAll(".rounded-full.bg-current").Should().HaveCount(12);
    }

    [Fact]
    public void StarRotate_FadesTwelveBarsInTurn()
    {
        var cut = RenderSpinner(typeof(MaviSpinnerStarRotate));

        var animations = Animations(cut);
        animations.First().Should().Be("mavi-spinner-start-rotate calc(1.2s * var(--mavi-spinner-pace, 1)) linear calc(-1.1s * var(--mavi-spinner-pace, 1)) infinite");
        animations.Last().Should().Be("mavi-spinner-start-rotate calc(1.2s * var(--mavi-spinner-pace, 1)) linear calc(0s * var(--mavi-spinner-pace, 1)) infinite");
        cut.FindAll("[style*='rotate: 330deg']").Should().ContainSingle();
    }

    [Fact]
    public void Roller_TrailsEightDots()
    {
        var animations = Animations(RenderSpinner(typeof(MaviSpinnerRoller)));

        animations.First().Should().Be("mavi-spinner-roller calc(1.2s * var(--mavi-spinner-pace, 1)) cubic-bezier(0.5, 0, 0.5, 1) calc(-0.036s * var(--mavi-spinner-pace, 1)) infinite");
        animations.Last().Should().Contain("calc(-0.288s * var(--mavi-spinner-pace, 1))");
    }

    [Fact]
    public void Grid_PulsesItsDotsCornerToCorner()
    {
        var animations = Animations(RenderSpinner(typeof(MaviSpinnerGrid)));

        animations.First().Should().Be("mavi-loader-grid calc(1.2s * var(--mavi-spinner-pace, 1)) linear calc(0s * var(--mavi-spinner-pace, 1)) infinite");
        animations.Last().Should().Contain("calc(-1.6s * var(--mavi-spinner-pace, 1))");
    }

    [Fact]
    public void Star_PulsesItsEightRaysInTurn()
    {
        var animations = Animations(RenderSpinner(typeof(MaviSpinnerStar)));

        animations.First().Should().Be("mavi-spinner-pulse calc(1s * var(--mavi-spinner-pace, 1)) linear calc(0s * var(--mavi-spinner-pace, 1)) infinite");
        animations.Last().Should().Contain("calc(0.875s * var(--mavi-spinner-pace, 1))");
    }

    [Fact]
    public void Equalizer_WavesFromTheCentre_WithOddAndEvenBarsAtTheirOwnSpeed()
    {
        var animations = Animations(RenderSpinner(typeof(MaviSpinnerEqualizer)));

        animations.Should().HaveCount(7);
        animations[0].Should().Be("mavi-loader-equalizer calc(1s * var(--mavi-spinner-pace, 1)) ease-in-out calc(-0.36s * var(--mavi-spinner-pace, 1)) infinite");
        animations[1].Should().Contain("calc(1.2s * var(--mavi-spinner-pace, 1))");
        animations[3].Should().Contain("calc(0s * var(--mavi-spinner-pace, 1))", "the centre bar leads the wave");
    }

    [Fact]
    public void Equalizer_DrawsItsLines_TallestInTheCentre_Invariantly()
    {
        using var _ = new CultureScope("de-DE", "de-DE");

        var cut = RenderSpinner(typeof(MaviSpinnerEqualizer), ("Lines", 9));
        var bars = cut.FindAll("[data-mavi-motion=essential]");

        bars.Should().HaveCount(9);
        bars[4].GetAttribute("style").Should().Contain("height: 18px");
        bars[0].GetAttribute("style").Should().Contain("height: 9.9px");
    }

    [Fact]
    public void Equalizer_ShowsItsLabel_InTheRolesSevenShade()
    {
        var cut = RenderSpinner(typeof(MaviSpinnerEqualizer), ("Label", "Loading data"), ("ThemeColorScheme", ThemeColorScheme.Success));

        var label = cut.FindAll("span").Single(span => span.TextContent.Trim() == "Loading data");
        label.ClassList.Should().Contain("text-(--theme-success-seven)");
    }

    [Theory]
    [MemberData(nameof(Spinners))]
    public void Spinner_PassesIdClassStyleAndAttributesToItsRoot(Type spinner)
    {
        var root = Root(RenderSpinner(spinner, ("Id", "busy"), ("Class", "mx-auto"), ("Style", "margin: 4px;"), ("data-testid", "spinner")));

        root.Id.Should().Be("busy");
        root.ClassList.Should().Contain("mx-auto");
        root.GetAttribute("style").Should().Contain("margin: 4px;");
        root.GetAttribute("data-testid").Should().Be("spinner");
    }

    // A class the built stylesheet lacks does nothing, as the equalizer's runtime-built delays did before 1.0.
    [Fact]
    public void EveryClassTheSpinnersRender_IsInTheBuiltStylesheet()
    {
        var css = LibraryStylesheet.Minified();
        var classes = new HashSet<string>();

        foreach (var spinner in AllSpinners)
        foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
        foreach (var size in Enum.GetValues<ElementSize>())
        {
            var cut = RenderSpinner(spinner, ("ThemeColorScheme", scheme), ("ElementSize", size), ("Label", "Loading"));
            foreach (var element in cut.FindAll("*"))
                classes.UnionWith(element.ClassList);
        }

        classes.Where(name => !css.Contains(LibraryStylesheet.ClassSelector(name))).Should().BeEmpty();
    }

    private IRenderedComponent<ContainerFragment> RenderSpinner(Type spinner, params (string Name, object Value)[] parameters) =>
        Render(builder =>
        {
            builder.OpenComponent(0, spinner);
            var sequence = 1;
            foreach (var (name, value) in parameters)
            {
                if (name == "Label" && spinner != typeof(MaviSpinnerEqualizer))
                    continue;

                builder.AddAttribute(sequence++, name, value);
            }

            builder.CloseComponent();
        });

    private static IElement Root(IRenderedComponent<ContainerFragment> cut) => cut.Find("[role=progressbar]");

    private static List<string> Animations(IRenderedComponent<ContainerFragment> cut) =>
        cut.FindAll("[style*='animation:']")
            .Select(part => part.GetAttribute("style")!)
            .Select(style => style[(style.IndexOf("animation:", StringComparison.Ordinal) + "animation:".Length)..].Trim().TrimEnd(';'))
            .ToList();
}
