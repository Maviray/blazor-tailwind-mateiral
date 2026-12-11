using System.Text.RegularExpressions;
using Maviray.Blazor.Components.Material.Components.DataDisplay;

namespace Maviray.Blazor.Components.Material.Tests.Components.DataDisplay;

public class MaviBadgeTests : ComponentTestBase
{
    [Fact]
    public void Badge_WithClickHandler_IsButton()
    {
        var clicks = 0;
        var cut = Render<MaviBadge>(p => p
            .Add(x => x.Icon, "lni lni-bell")
            .Add(x => x.Text, "3")
            .Add(x => x.OnClick, () => clicks++));

        cut.Find("button[type=button]").Click();

        clicks.Should().Be(1);
    }

    [Fact]
    public void Badge_WithoutClickHandler_IsSpan()
    {
        var cut = Render<MaviBadge>(p => p.Add(x => x.Text, "3"));

        cut.FindAll("button").Should().BeEmpty();
        cut.Find("*").TagName.Should().Be("SPAN");
    }

    [Fact]
    public void Badge_NameIncludesCount()
    {
        var cut = Render<MaviBadge>(p => p
            .Add(x => x.Icon, "lni lni-bell")
            .Add(x => x.Title, "Notifications")
            .Add(x => x.Text, "3"));

        Regex.Replace(cut.Find("*").TextContent, @"\s+", " ").Trim().Should().Be("Notifications 3");
        cut.FindAll("[aria-hidden=true]").Should().OnlyContain(e => !e.TextContent.Contains('3'));
    }

    [Fact]
    public void BadgeCount_IsTwelvePixelPill()
    {
        var cut = Render<MaviBadge>(p => p.Add(x => x.Text, "3"));

        var pill = cut.FindAll("span").Single(e => e.TextContent == "3");
        pill.ClassList.Should().Contain(["text-xs", "font-semibold", "min-w-5", "h-5", "rounded-full"]);
    }
}
