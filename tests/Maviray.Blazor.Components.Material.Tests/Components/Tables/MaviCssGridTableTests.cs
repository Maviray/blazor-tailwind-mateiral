using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.Tables;

namespace Maviray.Blazor.Components.Material.Tests.Components.Tables;

public class MaviCssGridTableTests : ComponentTestBase
{
    public MaviCssGridTableTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void Pagination_IsNamedButtons()
    {
        var cut = RenderGrid();

        cut.FindAll("nav[aria-label=Pagination] button[type=button]")
            .Select(b => b.GetAttribute("aria-label"))
            .Should().Equal("First page", "Previous page", "Next page", "Last page");
    }

    [Fact]
    public void Pagination_DisabledAtEnds()
    {
        var cut = RenderGrid();

        Button(cut, "First page").HasAttribute("disabled").Should().BeTrue();
        Button(cut, "Previous page").HasAttribute("disabled").Should().BeTrue();
        Button(cut, "Next page").HasAttribute("disabled").Should().BeFalse();

        Button(cut, "Last page").Click();

        Button(cut, "Next page").HasAttribute("disabled").Should().BeTrue();
        Button(cut, "Last page").HasAttribute("disabled").Should().BeTrue();
        Button(cut, "Previous page").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void SortableHeader_HasAriaSort()
    {
        var cut = RenderGrid();

        cut.Find("[role=columnheader]").GetAttribute("aria-sort").Should().Be("none");

        cut.Find("[role=columnheader] button[type=button]").Click();
        cut.Find("[role=columnheader]").GetAttribute("aria-sort").Should().Be("ascending");
        cut.Find("[role=columnheader] svg").ClassList.Should().NotContain("rotate-180");

        cut.Find("[role=columnheader] button[type=button]").Click();
        cut.Find("[role=columnheader]").GetAttribute("aria-sort").Should().Be("descending");
        cut.Find("[role=columnheader] svg").ClassList.Should().Contain("rotate-180");
    }

    [Fact]
    public void RowClick_RendersButtonCells()
    {
        TableClickData? clicked = null;
        var cut = Render<MaviCssGridTable>(p => p
            .Add(x => x.FetchData, Load)
            .Add(x => x.OnRowClick, data => clicked = data));

        var button = cut.Find("[role=cell] button[type=button]");
        button.ClassList.Should().Contain(["w-full", "text-left"]);

        button.Click();

        clicked.Should().NotBeNull();
    }

    [Fact]
    public void GridTable_HasTableRoles()
    {
        var cut = RenderGrid();

        cut.FindAll("[role=table]").Should().HaveCount(1);
        cut.FindAll("[role=rowgroup]").Should().HaveCount(2);
        cut.FindAll("[role=columnheader]").Should().HaveCount(1);
        cut.FindAll("[role=rowgroup]")[1].QuerySelectorAll("[role=row]").Should().NotBeEmpty()
            .And.OnlyContain(row => row.QuerySelectorAll("[role=cell]").Length > 0);
    }

    [Fact]
    public void GridTable_ScrollsInARegion()
    {
        var cut = RenderGrid();

        var region = cut.Find("[role=region][tabindex='0'][aria-label]");

        region.ClassList.Should().Contain("overflow-x-auto");
        region.GetAttribute("aria-label").Should().Be("Table");
    }

    private IRenderedComponent<MaviCssGridTable> RenderGrid() =>
        Render<MaviCssGridTable>(p => p.Add(x => x.FetchData, Load));

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<MaviCssGridTable> cut, string label) =>
        cut.Find($"nav[aria-label=Pagination] button[aria-label='{label}']");

    private static Task<TableDataCollection> Load() =>
        Task.FromResult(TableDataCollectionFactory.FromDataSource(
            Enumerable.Range(1, 25).Select(i => new Item { Name = $"Item {i:00}" }).ToList()));

    private sealed class Item : ITableDataItem
    {
        public int Id { get; init; }
        public string? Guid { get; init; }
        public IEnumerable<MaviTableRowContextMenuItem> ContextMenu => [];

        [Maviray.Blazor.Components.Core.Attributes.TableColumn(1)]
        public string Name { get; init; } = string.Empty;
    }
}
