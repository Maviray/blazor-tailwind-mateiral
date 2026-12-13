using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Theme;

public class ThemeContrastTests
{
    private const double TEXT_CONTRAST = 4.5;
    private const double NON_TEXT_CONTRAST = 3.0;

    public static TheoryData<string> Roles =>
        new(Enum.GetValues<ThemeColorScheme>().Select(scheme => scheme.ToString().ToLowerInvariant()));

    private static string Hex(string variable) => ThemeVariables.ResolveHex(variable);

    [Fact]
    public void ContrastRatio_MatchesWcagExamples()
    {
        ContrastRatio.Between("#000000", "#FFFFFF").Should().BeApproximately(21, 0.001);
        ContrastRatio.Between("#767676", "#FFFFFF").Should().BeApproximately(4.54, 0.01);
    }

    [Theory]
    [MemberData(nameof(Roles))]
    public void FillAndOn_MeetTextContrast(string role)
    {
        var on = Hex($"--theme-on-{role}");

        ContrastRatio.Between(on, Hex($"--theme-{role}-fill")).Should().BeGreaterThanOrEqualTo(TEXT_CONTRAST);
        ContrastRatio.Between(on, Hex($"--theme-{role}-fill-hover")).Should().BeGreaterThanOrEqualTo(TEXT_CONTRAST);
    }

    [Theory]
    [MemberData(nameof(Roles))]
    public void RoleText_MeetsTextContrastOnWhite(string role) =>
        ContrastRatio.Between(Hex($"--theme-{role}-text"), "#FFFFFF").Should().BeGreaterThanOrEqualTo(TEXT_CONTRAST);

    [Theory]
    [MemberData(nameof(Roles))]
    public void OnTonal_MeetsTextContrast(string role) =>
        ContrastRatio.Between(Hex($"--theme-on-{role}-tonal"), Hex($"--theme-{role}-tonal"))
            .Should().BeGreaterThanOrEqualTo(TEXT_CONTRAST);

    [Fact]
    public void FieldBorder_MeetsNonTextContrast() =>
        ContrastRatio.Between(Hex("--theme-default-eight"), "#FFFFFF").Should().BeGreaterThanOrEqualTo(NON_TEXT_CONTRAST);

    [Fact]
    public void FocusColors_MeetNonTextContrast()
    {
        ContrastRatio.Between(Hex("--theme-primary-ten"), "#FFFFFF").Should().BeGreaterThanOrEqualTo(NON_TEXT_CONTRAST);
        ContrastRatio.Between(Hex("--theme-light-one"), Hex("--theme-dark-eight")).Should().BeGreaterThanOrEqualTo(NON_TEXT_CONTRAST);
    }

    [Fact]
    public void ThemeColorScheme_AppendsThreeRoles()
    {
        Enum.GetValues<ThemeColorScheme>().Should().HaveCount(12);
        ((int)ThemeColorScheme.Light).Should().Be(8);
        ((int)ThemeColorScheme.Tertiary).Should().Be(9);
        ((int)ThemeColorScheme.Accent).Should().Be(10);
        ((int)ThemeColorScheme.Highlight).Should().Be(11);
    }
}
