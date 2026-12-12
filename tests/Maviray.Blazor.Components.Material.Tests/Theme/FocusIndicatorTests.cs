using AngleSharp.Dom;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.Menus;
using Maviray.Blazor.Components.Material.Components.Tabs;
using Maviray.Blazor.Components.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Blazor.Components.Material.Tests.Theme;

/// <summary>
///     Every focusable control relies on the global <c>:focus-visible</c> outline, so none of them may
///     switch the outline off.
/// </summary>
public class FocusIndicatorTests : ComponentTestBase
{
    public FocusIndicatorTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public static TheoryData<string, Func<BunitContext, IElement>> FocusableControls => new()
    {
        { "filled button", c => c.Render<MaviButton>(p => p.Add(x => x.ElementVariant, ElementVariant.Filled)).Find("button") },
        { "outlined button", c => c.Render<MaviButton>(p => p.Add(x => x.ElementVariant, ElementVariant.Outlined)).Find("button") },
        { "text button", c => c.Render<MaviButton>(p => p.Add(x => x.ElementVariant, ElementVariant.Text)).Find("button") },
        { "icon button", c => c.Render<MaviButtonIcon>(p => p.Add(x => x.Icon, "fa fa-star")).Find("button") },
        { "link", c => c.Render<MaviLink>(p => p.Add(x => x.Href, "/")).Find("a") },
        { "tab", c => c.Render<MaviTab>(p => p.Add(x => x.Id, "tab-a")).Find("button") }
    };

    [Theory]
    [MemberData(nameof(FocusableControls))]
    public void Controls_DoNotSuppressFocusOutline(string name, Func<BunitContext, IElement> renderFocusable)
    {
        var classes = renderFocusable(this).ClassList;

        name.Should().NotBeNullOrEmpty();
        classes.Should().NotContain("outline-none");
        classes.Should().NotContain("focus:outline-none");
        classes.Should().NotContain("focus-visible:outline-none");
    }

    [Fact]
    public void DarkMenu_SetsLightFocusColor()
    {
        Services.AddScoped<ICircuitStateService, CircuitStateService>();

        var cut = Render<MaviMenuVertical>(p => p.Add(x => x.DarkMode, true));

        cut.Find("nav").ClassList.Should().Contain("[--mavi-focus-color:var(--theme-light-one)]");
    }

    [Fact]
    public void NavLinkRecipes_HaveNoWidthlessFocusRings()
    {
        var recipes = typeof(Maviray.Blazor.Components.Material.Constants.Tailwind.Theme.NavLink)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!);

        foreach (var recipe in recipes)
            recipe.Should().NotMatchRegex(@"focus(-visible)?:ring-\(");
    }
}
