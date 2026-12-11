using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.Tables;

namespace Maviray.Blazor.Components.Material.Tests.Components.Tables;

public class MaviInMemoryTableTests : ComponentTestBase
{
    public MaviInMemoryTableTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void NewParametersFromParent_AreRendered()
    {
        var cut = Render<MaviInMemoryTable>(p => p
            .Add(x => x.FetchData, LoadEmptyAsync)
            .Add(x => x.NoDataContent, "<p>Loading soon</p>"));
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Loading soon"));

        cut.Render(p => p.Add(x => x.NoDataContent, "<p>Nothing here yet</p>"));

        cut.Markup.Should().Contain("Nothing here yet");
    }

    [Fact]
    public void RowContextMenu_RendersItemsOnlyWhenOpen()
    {
        var cut = Render<MaviInMemoryTable>(p => p
            .Add(x => x.FetchData, () => Task.FromResult(TableDataCollectionFactory.FromDataSource([new Item { Name = "Report" }]))));

        DeleteButtons(cut).Should().BeEmpty();

        cut.Find("tbody [data-context-menu-id] > button").Click();

        DeleteButtons(cut).Should().HaveCount(1);
    }

    [Fact]
    public void Pagination_IsNamedButtons()
    {
        var cut = RenderPagedTable();

        PaginationLabels(cut).Should().Equal("First page", "Previous page", "Next page", "Last page");
    }

    [Fact]
    public void Pagination_DisabledAtEnds()
    {
        var cut = RenderPagedTable();

        PaginationButton(cut, "First page").HasAttribute("disabled").Should().BeTrue();
        PaginationButton(cut, "Previous page").HasAttribute("disabled").Should().BeTrue();
        PaginationButton(cut, "Next page").HasAttribute("disabled").Should().BeFalse();
        PaginationButton(cut, "Last page").HasAttribute("disabled").Should().BeFalse();

        PaginationButton(cut, "Last page").Click();

        PaginationButton(cut, "First page").HasAttribute("disabled").Should().BeFalse();
        PaginationButton(cut, "Previous page").HasAttribute("disabled").Should().BeFalse();
        PaginationButton(cut, "Next page").HasAttribute("disabled").Should().BeTrue();
        PaginationButton(cut, "Last page").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void SortableHeader_HasAriaSort()
    {
        var cut = RenderPagedTable();

        cut.Find("thead th[aria-sort]").GetAttribute("aria-sort").Should().Be("none");

        cut.Find("thead th[aria-sort] button[type=button]").Click();
        cut.Find("thead th[aria-sort]").GetAttribute("aria-sort").Should().Be("ascending");

        cut.Find("thead th[aria-sort] button[type=button]").Click();
        cut.Find("thead th[aria-sort]").GetAttribute("aria-sort").Should().Be("descending");
    }

    [Fact]
    public void AscendingArrow_PointsUp()
    {
        var cut = RenderPagedTable();

        cut.Find("thead th[aria-sort] button").Click();
        cut.Find("thead th[aria-sort] svg").ClassList.Should().NotContain("rotate-180");

        cut.Find("thead th[aria-sort] button").Click();
        cut.Find("thead th[aria-sort] svg").ClassList.Should().Contain("rotate-180");
    }

    [Fact]
    public void UnsortableHeader_HasNoAriaSort()
    {
        var cut = RenderPagedTable();

        var headers = cut.FindAll("thead tr:first-child th");

        headers.Last().HasAttribute("aria-sort").Should().BeFalse();
        headers.Count(h => h.HasAttribute("aria-sort")).Should().Be(1);
    }

    [Fact]
    public void RowClick_RendersButtonCells()
    {
        TableClickData? clicked = null;
        var cut = Render<MaviInMemoryTable>(p => p
            .Add(x => x.FetchData, () => Task.FromResult(TableDataCollectionFactory.FromDataSource([new Item { Name = "Report" }])))
            .Add(x => x.OnRowClick, data => clicked = data));

        var button = cut.Find("tbody td button[type=button]");
        button.ClassList.Should().Contain(["w-full", "text-left"]);

        button.Click();

        clicked.Should().NotBeNull();
    }

    [Fact]
    public void WithoutRowClick_CellsAreNotButtons()
    {
        var cut = RenderPagedTable();

        cut.FindAll("tbody td button[type=button].w-full").Should().BeEmpty();
    }

    private IRenderedComponent<MaviInMemoryTable> RenderPagedTable() =>
        Render<MaviInMemoryTable>(p => p
            .Add(x => x.FetchData, () => Task.FromResult(TableDataCollectionFactory.FromDataSource(
                Enumerable.Range(1, 25).Select(i => new Item { Name = $"Item {i:00}" }).ToList()))));

    private static IEnumerable<string?> PaginationLabels(IRenderedComponent<MaviInMemoryTable> cut) =>
        cut.FindAll("nav[aria-label=Pagination] button[type=button]").Select(b => b.GetAttribute("aria-label"));

    private static AngleSharp.Dom.IElement PaginationButton(IRenderedComponent<MaviInMemoryTable> cut, string label) =>
        cut.Find($"nav[aria-label=Pagination] button[aria-label='{label}']");

    private static IEnumerable<AngleSharp.Dom.IElement> DeleteButtons(IRenderedComponent<MaviInMemoryTable> cut) =>
        cut.FindAll("button").Where(b => b.TextContent.Trim() == "Delete");

    private static async Task<TableDataCollection> LoadEmptyAsync()
    {
        await Task.Yield();
        return new();
    }

    private sealed class Item : ITableDataItem
    {
        public int Id { get; init; }
        public string? Guid { get; init; }
        public IEnumerable<MaviTableRowContextMenuItem> ContextMenu => [new() { Key = "delete", Title = "Delete" }];

        [Maviray.Blazor.Components.Core.Attributes.TableColumn(1)]
        public string Name { get; init; } = string.Empty;
    }
}
