using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Constants;

namespace Maviray.Blazor.Components.Material.Tests.Theme;

public class ThemeRoleClassesTests
{
    public static TheoryData<ThemeColorScheme> Schemes => new(Enum.GetValues<ThemeColorScheme>());

    [Theory]
    [MemberData(nameof(Schemes))]
    public void EveryScheme_HasItsRoleClasses(ThemeColorScheme scheme)
    {
        var role = scheme.ToString().ToLowerInvariant();

        var classes = ThemeRoleClasses.For(scheme);

        classes.RoleName.Should().Be(role);
        classes.Fill.Should().Be($"bg-(--theme-{role}-fill)");
        classes.FillBorder.Should().Be($"border-(--theme-{role}-fill)");
        classes.FillHover.Should().Be($"hover:bg-(--theme-{role}-fill-hover)");
        classes.OnFill.Should().Be($"text-(--theme-on-{role})");
        classes.Text.Should().Be($"text-(--theme-{role}-text)");
        classes.Stroke.Should().Be($"stroke-(--theme-{role}-text)");
        classes.TextBg.Should().Be($"bg-(--theme-{role}-text)");
        classes.Border.Should().Be($"border-(--theme-{role}-text)");
        classes.Tonal.Should().Be($"bg-(--theme-{role}-tonal)");
        classes.TonalBorder.Should().Be($"border-(--theme-{role}-tonal)");
        classes.TonalDivide.Should().Be($"divide-(--theme-{role}-tonal)");
        classes.TonalHover.Should().Be($"hover:bg-(--theme-{role}-tonal)");
        classes.OnTonal.Should().Be($"text-(--theme-on-{role}-tonal)");
    }
}
