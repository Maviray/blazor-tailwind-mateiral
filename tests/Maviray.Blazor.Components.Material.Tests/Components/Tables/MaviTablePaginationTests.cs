using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.DataDisplay.Icons;
using Maviray.Blazor.Components.Material.Components.Tables;

namespace Maviray.Blazor.Components.Material.Tests.Components.Tables;

public class MaviTablePaginationTests : ComponentTestBase
{
    [Fact]
    public void PageButtons_UseGivenTexts()
    {
        var cut = Render<MaviTablePagination>(p => p
            .Add(x => x.CurrentPage, 2)
            .Add(x => x.PageCount, 3)
            .Add(x => x.FirstPageText, "Erste Seite")
            .Add(x => x.PreviousPageText, "Vorherige Seite")
            .Add(x => x.NextPageText, "Nächste Seite")
            .Add(x => x.LastPageText, "Letzte Seite"));

        Labels(cut).Should().Equal("Erste Seite", "Vorherige Seite", "Nächste Seite", "Letzte Seite");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void BlankText_FallsBackToDefaultName(string? blank)
    {
        var cut = Render<MaviTablePagination>(p => p
            .Add(x => x.FirstPageText, blank)
            .Add(x => x.PreviousPageText, blank)
            .Add(x => x.NextPageText, blank)
            .Add(x => x.LastPageText, blank));

        Labels(cut).Should().Equal("First page", "Previous page", "Next page", "Last page");
    }

    [Fact]
    public void Arrows_AreMaviIcons()
    {
        var cut = Render<MaviTablePagination>();

        var icons = cut.FindComponents<MaviIcon>();
        icons.Select(i => i.Instance.Name).Should().Equal(
            IconName.ChevronDoubleLeft, IconName.ChevronLeft, IconName.ChevronRight, IconName.ChevronDoubleRight);
        cut.FindAll("nav button svg").Should().HaveCount(4)
            .And.AllSatisfy(svg => svg.GetAttribute("aria-hidden").Should().Be("true"));
    }

    [Fact]
    public void TableParameters_Defaults_AreTheButtonNames()
    {
        var parameters = new TableParameters();

        parameters.GoToFirstPageText.Should().Be("First page");
        parameters.GoToPreviousPageText.Should().Be("Previous page");
        parameters.GoToNextPageText.Should().Be("Next page");
        parameters.GoToLastPageText.Should().Be("Last page");
    }

    [Fact]
    public void TableParameters_HasNoSelectColumnOrSortOrder()
    {
        typeof(TableParameters).GetProperty("DisplaySelectColumn").Should().BeNull();
        typeof(TableParameters).GetProperty("SortOrder").Should().BeNull();
    }

    private static IEnumerable<string?> Labels(IRenderedComponent<MaviTablePagination> cut) =>
        cut.FindAll("nav button").Select(b => b.GetAttribute("aria-label"));
}
