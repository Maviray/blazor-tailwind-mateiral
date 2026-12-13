using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

/// <summary>
///     Display, Hide and the dismiss button change what the alert shows, never its parameters, because a parent
///     re-render re-sends the parameters and would reset anything the alert wrote to them. A parameter the parent
///     changes still wins.
/// </summary>
public class MaviAlertTests : ComponentTestBase
{
    private IRenderedComponent<MaviAlert> RenderAlert(bool dismissible = false, Action<string>? onDismiss = null)
    {
        return Render<MaviAlert>(p =>
        {
            p.Add(x => x.Text, "p");
            p.Add(x => x.ThemeColorScheme, ThemeColorScheme.Info);
            p.Add(x => x.ElementVariant, ElementVariant.Outlined);
            p.Add(x => x.Dismissible, dismissible);

            if (onDismiss is not null)
            {
                p.Add(x => x.OnDismiss, onDismiss);
            }
        });
    }

    private static Task DisplayShown(IRenderedComponent<MaviAlert> cut)
    {
        return cut.InvokeAsync(() => cut.Instance.Display("T", "shown", ElementVariant.Filled, ThemeColorScheme.Alert));
    }

    private static void RerenderWithSameParameters(IRenderedComponent<MaviAlert> cut)
    {
        cut.Render(p =>
        {
            p.Add(x => x.Text, "p");
            p.Add(x => x.ThemeColorScheme, ThemeColorScheme.Info);
            p.Add(x => x.ElementVariant, ElementVariant.Outlined);
        });
    }

    private static string AlertFilledClasses()
    {
        var set = ThemeRoleClasses.For(ThemeColorScheme.Alert);

        return $"{set.Fill} {set.OnFill}";
    }

    [Fact]
    public async Task Display_DoesNotWriteParameters()
    {
        var cut = RenderAlert();

        await cut.InvokeAsync(() => cut.Instance.Display("T", "shown", ElementVariant.Filled, ThemeColorScheme.Alert));

        cut.Markup.Should().Contain("T").And.Contain("shown");
        cut.Find("[role=alert]").ClassName.Should().Contain(AlertFilledClasses());
        cut.Instance.Text.Should().Be("p");
        cut.Instance.ThemeColorScheme.Should().Be(ThemeColorScheme.Info);
        cut.Instance.ElementVariant.Should().Be(ElementVariant.Outlined);
        cut.Instance.Title.Should().BeNull();
    }

    [Fact]
    public async Task ParentRerenderWithSameParameters_KeepsDisplayedValues()
    {
        var cut = RenderAlert();
        await DisplayShown(cut);

        RerenderWithSameParameters(cut);

        cut.Markup.Should().Contain("shown");
        cut.Find("[role=alert]").ClassName.Should().Contain(AlertFilledClasses());
    }

    [Fact]
    public async Task ParentChangesText_ReplacesShownText()
    {
        var cut = RenderAlert();
        await DisplayShown(cut);

        cut.Render(p => p.Add(x => x.Text, "new"));

        cut.Markup.Should().Contain("new").And.NotContain("shown");
    }

    [Fact]
    public async Task Hide_ThenParentRerender_StaysHidden()
    {
        var cut = RenderAlert();
        await DisplayShown(cut);

        await cut.InvokeAsync(() => cut.Instance.Hide());
        RerenderWithSameParameters(cut);

        cut.Markup.Trim().Should().BeEmpty();
    }

    [Fact]
    public async Task TwoArgumentDisplay_AfterFourArgumentDisplay_ShowsConfiguredLook()
    {
        var cut = RenderAlert();
        await DisplayShown(cut);
        await cut.InvokeAsync(() => cut.Instance.Hide());

        await cut.InvokeAsync(() => cut.Instance.Display("Saved", "ok"));

        var set = ThemeRoleClasses.For(ThemeColorScheme.Info);
        var alert = cut.Find("[role=alert]");
        alert.ClassName.Should().Contain($"border-2 {set.Border} {set.Text}");
        alert.ClassName.Should().NotContain(AlertFilledClasses());
        cut.Find("svg").GetAttribute("data-icon").Should().Be(nameof(IconName.LightBulb));
    }

    [Fact]
    public async Task Dismiss_ClearsShownTextNotParameters()
    {
        string? dismissedId = null;
        var cut = RenderAlert(true, id => dismissedId = id);
        await cut.InvokeAsync(() => cut.Instance.Display("T", "shown"));

        await cut.Find("button[aria-label=Close]").ClickAsync(new());

        dismissedId.Should().Be(cut.Instance.Id);
        cut.Markup.Trim().Should().BeEmpty();
        cut.Instance.Text.Should().Be("p");
    }
}
