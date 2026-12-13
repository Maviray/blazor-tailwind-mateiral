using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Components.Tables;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

public class ProgressTests : ComponentTestBase
{
    public static TheoryData<ThemeColorScheme> Schemes => new(Enum.GetValues<ThemeColorScheme>());

    public ProgressTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void Circular_IsNamedProgressbar()
    {
        var bar = Render<MaviProgressCircular>(p => p.Add(x => x.Label, "Saving")).Find("[role=progressbar]");

        bar.GetAttribute("aria-label").Should().Be("Saving");
        Render<MaviProgressCircular>().Find("[role=progressbar]").GetAttribute("aria-label").Should().Be("Loading");
    }

    [Fact]
    public void Linear_IsNamedProgressbar()
    {
        var bar = Render<MaviProgressLinear>(p => p.Add(x => x.Label, "Uploading")).Find("[role=progressbar]");

        bar.GetAttribute("aria-label").Should().Be("Uploading");
        Render<MaviProgressLinear>().Find("[role=progressbar]").GetAttribute("aria-label").Should().Be("Loading");
    }

    [Theory]
    [InlineData(40, "40")]
    [InlineData(250, "100")]
    [InlineData(-5, "0")]
    public void Circular_Determinate_HasValueNow(double value, string expected)
    {
        var bar = Render<MaviProgressCircular>(p => p.Add(x => x.Value, value)).Find("[role=progressbar]");

        bar.GetAttribute("aria-valuemin").Should().Be("0");
        bar.GetAttribute("aria-valuemax").Should().Be("100");
        bar.GetAttribute("aria-valuenow").Should().Be(expected);
    }

    [Theory]
    [InlineData(40, "40")]
    [InlineData(250, "100")]
    [InlineData(-5, "0")]
    public void Linear_Determinate_HasValueNow(double value, string expected)
    {
        var cut = Render<MaviProgressLinear>(p => p.Add(x => x.Value, value));
        var bar = cut.Find("[role=progressbar]");

        bar.GetAttribute("aria-valuemin").Should().Be("0");
        bar.GetAttribute("aria-valuemax").Should().Be("100");
        bar.GetAttribute("aria-valuenow").Should().Be(expected);
        cut.Markup.Should().Contain($"width: {expected}%");
    }

    [Fact]
    public void Indeterminate_HasNoValueNow()
    {
        foreach (var bar in new[]
                 {
                     Render<MaviProgressCircular>().Find("[role=progressbar]"),
                     Render<MaviProgressLinear>().Find("[role=progressbar]")
                 })
        {
            bar.HasAttribute("aria-valuenow").Should().BeFalse();
            bar.HasAttribute("aria-valuemin").Should().BeFalse();
            bar.HasAttribute("aria-valuemax").Should().BeFalse();
        }
    }

    [Theory]
    [InlineData(ElementSize.Small, "size-5")]
    [InlineData(ElementSize.Regular, "size-8")]
    [InlineData(ElementSize.Large, "size-12")]
    public void Circular_Sizes(ElementSize size, string expected)
    {
        var bar = Render<MaviProgressCircular>(p => p.Add(x => x.ElementSize, size)).Find("[role=progressbar]");

        bar.ClassList.Should().Contain(expected);
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void UsesRoleText(ThemeColorScheme scheme)
    {
        var role = ThemeRoleClasses.For(scheme);

        var circular = Render<MaviProgressCircular>(p => p.Add(x => x.ThemeColorScheme, scheme)).Markup;
        var linear = Render<MaviProgressLinear>(p => p.Add(x => x.ThemeColorScheme, scheme)).Markup;

        circular.Should().Contain(role.Stroke);
        linear.Should().Contain(role.TextBg);
        circular.Should().Contain("stroke-(--theme-default-three)");
        linear.Should().Contain("bg-(--theme-default-three)");
        RoleShadeGuard.ShouldUseRoleTokensOnly(circular);
        RoleShadeGuard.ShouldUseRoleTokensOnly(linear);
    }

    [Fact]
    public void DefaultScheme_IsPrimary()
    {
        Render<MaviProgressCircular>().Markup.Should().Contain("stroke-(--theme-primary-text)");
        Render<MaviProgressLinear>().Markup.Should().Contain("bg-(--theme-primary-text)");
    }

    [Fact]
    public void KeepsEssentialMotion()
    {
        var circular = Render<MaviProgressCircular>();
        var linear = Render<MaviProgressLinear>();

        foreach (var cut in new[] { circular.Markup, linear.Markup })
        {
            cut.Should().Contain("data-mavi-motion=\"essential\"");
            cut.Should().Contain("motion-reduce:[animation-duration:");
        }
    }

    [Fact]
    public void Determinate_DoesNotAnimate()
    {
        Render<MaviProgressCircular>(p => p.Add(x => x.Value, 50)).Markup.Should().NotContain("animate-");
        Render<MaviProgressLinear>(p => p.Add(x => x.Value, 50)).Markup.Should().NotContain("animate-");
    }

    [Fact]
    public async Task Dialog_BusyShowsCircularProgress()
    {
        var dialog = Render<MaviDialog>(p => p.Add(x => x.Id, "dlg"));
        await dialog.InvokeAsync(() => dialog.Instance.Display(new MaviDialogBaseParameters { Title = "Dialog" }));
        await dialog.InvokeAsync(() => dialog.Instance.SetBusy());

        var bar = dialog.Find("[role=progressbar]");

        bar.ClassList.Should().Contain("size-8");
        dialog.Markup.Should().NotContain("inline-block relative w-20 h-20");
    }

    [Fact]
    public async Task Dialog_BusyProgressSize_SizesTheProgressCircle()
    {
        var dialog = Render<MaviDialog>(p => p.Add(x => x.Id, "dlg"));
        await dialog.InvokeAsync(() => dialog.Instance.Display(new MaviDialogBaseParameters { Title = "Dialog", ProgressSize = ElementSize.Large }));
        await dialog.InvokeAsync(() => dialog.Instance.SetBusy());

        dialog.Find("[role=progressbar]").ClassList.Should().Contain("size-12");
    }

    [Fact]
    public void Table_LoadingShowsCircularProgress_InMemory()
    {
        var cut = Render<MaviInMemoryTable>(p => p.Add(x => x.FetchData, NeverLoads));

        cut.Find("[role=progressbar]").ClassList.Should().Contain("size-8");
    }

    [Fact]
    public void Table_LoadingShowsCircularProgress_CssGrid()
    {
        var cut = Render<MaviCssGridTable>(p => p.Add(x => x.FetchData, NeverLoads));

        cut.Find("[role=progressbar]").ClassList.Should().Contain("size-8");
    }

    [Theory]
    [InlineData(BackdropOpacity.Darken)]
    [InlineData(BackdropOpacity.Lighten)]
    public void Backdrop_UsesThemeBlackAndWhite(BackdropOpacity opacity)
    {
        var markup = Render<MaviBackdrop>(p => p.Add(x => x.Opacity, opacity).Add(x => x.Visible, true)).Markup;

        markup.Should().NotMatchRegex(@"\bbg-(black|white)\b");
        markup.Should().Contain(opacity == BackdropOpacity.Darken ? "bg-(--color-black)/30" : "bg-(--color-white)/70");
    }

    private static Task<TableDataCollection> NeverLoads() => new TaskCompletionSource<TableDataCollection>().Task;
}
