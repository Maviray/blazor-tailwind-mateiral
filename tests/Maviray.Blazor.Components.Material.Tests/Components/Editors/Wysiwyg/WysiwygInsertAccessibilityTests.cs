using Bunit;
using Maviray.Blazor.Components.Material.Components.Editors.Wysiwyg;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Editors.Wysiwyg;

public class WysiwygInsertAccessibilityTests : ComponentTestBase
{
    public WysiwygInsertAccessibilityTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void ImageInput_IsVisuallyHiddenNotRemoved()
    {
        var cut = Render<WysiwygEditor>();

        var input = cut.Find("input[type='file']");
        input.ClassList.Should().Contain("sr-only");
        input.ClassList.Should().NotContain("hidden");
        input.GetAttribute("aria-label").Should().Be("Insert image");
        input.HasAttribute("hidden").Should().BeFalse();
    }

    [Fact]
    public async Task TablePickerCells_AreNamedButtons()
    {
        JSInterop.Setup<string>("insertTable", _ => true).SetResult("");
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='table']").ClickAsync(new());
        var cell = cut.Find("button[aria-label='3 \u00d7 4 table']");
        cell.GetAttribute("type").Should().Be("button");
        await cell.ClickAsync(new());

        var inv = JSInterop.Invocations["insertTable"].Last();
        inv.Arguments[1].Should().Be(3);
        inv.Arguments[2].Should().Be(4);
    }

    [Fact]
    public async Task LinkFields_HaveLabels()
    {
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='link']").ClickAsync(new());

        var inputs = cut.FindAll("[data-mavi-popover='link'] input");
        inputs.Count.Should().Be(2);
        foreach (var input in inputs)
        {
            var id = input.GetAttribute("id");
            id.Should().NotBeNullOrEmpty();
            cut.FindAll($"label[for='{id}']").Count.Should().Be(1);
        }
    }

    [Fact]
    public void ImageLabel_DrawsFocusWhenInputIsFocused()
    {
        var cut = Render<WysiwygEditor>();

        var label = cut.Find("input[type='file']").ParentElement!;
        label.TagName.Should().Be("LABEL");
        label.ClassList.Should().Contain("relative");
        label.ClassList.Should().Contain("has-[:focus-visible]:outline-2");
        label.ClassList.Should().Contain("has-[:focus-visible]:outline-offset-2");
        label.ClassList.Should().Contain("has-[:focus-visible]:outline-(--mavi-focus-color,var(--mavi-focus-default))");
        LibraryStylesheet.Minified().Should().Contain(
            LibraryStylesheet.ClassSelector("has-[:focus-visible]:outline-(--mavi-focus-color,var(--mavi-focus-default))"));
    }

    // The link fields and the code area draw the global focus outline, so nothing may switch it off.
    [Fact]
    public async Task LinkFieldsAndCodeArea_KeepTheFocusOutline()
    {
        JSInterop.Setup<string>("getHtml", _ => true).SetResult("<p>raw</p>");
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='link']").ClickAsync(new());
        var fields = cut.FindAll("[data-mavi-popover='link'] input").ToList();
        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());
        fields.Add(cut.Find("[data-mavi-wysiwyg-codearea]"));

        fields.Should().HaveCount(3);
        fields.Should().AllSatisfy(field => field.ClassList.Should().NotContain(c => c.Contains("outline-none")));
    }
}
