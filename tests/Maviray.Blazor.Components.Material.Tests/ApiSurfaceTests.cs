using System.Reflection;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Constants;

namespace Maviray.Blazor.Components.Material.Tests;

public class ApiSurfaceTests
{
    private const BindingFlags ALL = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    [Theory]
    [InlineData("SetThemeColors")]
    [InlineData("ThemeTextLightColor")]
    [InlineData("ThemeTextDarkColor")]
    [InlineData("ThemeBorderLightColor")]
    [InlineData("ThemeBorderDarkColor")]
    [InlineData("ThemeBorderHoverColor")]
    [InlineData("BorderAlertColor")]
    public void InputBase_HasNoThemeColorMember(string name) =>
        typeof(MaviMaterialInputBase<>).GetMember(name, ALL).Should().BeEmpty();

    [Fact]
    public void NavLink_KeepsOnlyItsUsedRecipes() =>
        typeof(Tailwind.Theme.NavLink).GetFields().Select(f => f.Name).Should().BeEquivalentTo(
            "ICON_CONTAINER", "BASE", "SURROUND", "DISABLED", "LINK_UNDERLINE", "LINK_TEXT");

    [Fact]
    public void DialogParameters_NameTheProgressSize()
    {
        typeof(MaviDialogBaseParameters).GetProperty("ProgressSize").Should().NotBeNull();
        typeof(MaviDialogBaseParameters).GetProperty("SpinnerSize").Should().BeNull();
    }

    [Theory]
    [InlineData(typeof(MaviToastr))]
    [InlineData(typeof(MaviToastNotification))]
    public void ToastTypes_LiveInTheFeedbackNamespace(Type type) =>
        type.Namespace.Should().Be("Maviray.Blazor.Components.Material.Components.Feedback");
}
