using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Models.Buttons;
using Maviray.Blazor.Components.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Maviray.Blazor.Components.Material.Components.Display;
using Maviray.Blazor.Components.Material.Components.ErrorHandlers;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Components.Menus;
using Maviray.Blazor.Components.Material.Constants;

namespace Maviray.Blazor.Components.Material.Tests.Components;

public class ReadableLabelTests : ComponentTestBase
{
    [Theory]
    [InlineData(ElementSize.Small, "h-8", "text-[13px]")]
    [InlineData(ElementSize.Regular, "h-10", "text-sm")]
    [InlineData(ElementSize.Large, "h-12", "text-base")]
    public void Button_SizeSetsHeightAndLabel(ElementSize size, string height, string text)
    {
        var cut = Render<MaviButton>(p => p
            .Add(b => b.Title, "Save")
            .Add(b => b.ElementSize, size));

        var classes = cut.Find("button").ClassList;

        classes.Should().Contain([height, text, "font-semibold"]);
    }

    [Theory]
    [InlineData(ElementSize.Small, "h-8", "text-[13px]")]
    [InlineData(ElementSize.Regular, "h-10", "text-sm")]
    [InlineData(ElementSize.Large, "h-12", "text-base")]
    public void ButtonGroup_SizeMatchesButton(ElementSize size, string height, string text)
    {
        var cut = Render<MaviButtonGroup>(p => p
            .Add(g => g.ElementSize, size)
            .Add(g => g.Buttons, [new ButtonModel { Title = "One" }, new ButtonModel { Title = "Two" }]));

        foreach (var button in cut.FindAll("button"))
        {
            button.ClassList.Should().Contain(height);
            var label = button.QuerySelector("span")!;
            label.ClassList.Should().Contain([text, "font-semibold"]);
        }
    }

    [Theory]
    [InlineData(ElementSize.Small, "text-[13px]")]
    [InlineData(ElementSize.Regular, "text-sm")]
    [InlineData(ElementSize.Large, "text-base")]
    public void Chip_LabelSizes(ElementSize size, string text)
    {
        var cut = Render<MaviChip>(p => p
            .Add(c => c.Text, "Tag")
            .Add(c => c.ElementSize, size));

        cut.Find("div").ClassList.Should().Contain(text);
        var label = cut.Find("span");
        label.ClassList.Should().Contain([text, "font-semibold"]);
        label.ClassList.Should().NotContain("tracking-wide");
        cut.Find("div").ClassList.Should().NotContain("tracking-wide");
    }

    [Theory]
    [InlineData(ElementSize.Small)]
    [InlineData(ElementSize.Regular)]
    [InlineData(ElementSize.Large)]
    public void MenuCountPill_IsTwelvePixelSemibold(ElementSize size)
    {
        Services.AddScoped<ICircuitStateService, CircuitStateService>();
        var item = new MenuItem { Title = "Inbox", Icon = "fa fa-inbox", BadgeText = "3" };
        var cut = Render<MaviMenuVertical>(p => p
            .Add(m => m.ElementSize, size)
            .Add(m => m.PullMenuItems, () => Task.FromResult<IEnumerable<Core.Interfaces.IMenuItem>>([item])));

        var pill = cut.FindAll("nav span").Single(d => d.TextContent == "3" && d.ChildElementCount == 0);

        pill.ClassList.Should().Contain(["text-xs", "font-semibold"]);
        pill.ClassList.Should().NotContain("tracking-wide");
    }

    [Fact]
    public void LabelRecipes_AreSemibold()
    {
        string[] recipes =
        [
            Tailwind.Theme.Typography.LABEL_SMALL, Tailwind.Theme.Typography.LABEL_MEDIUM,
            Tailwind.Theme.Typography.LABEL_LARGE, Tailwind.Theme.Typography.LABEL_XL
        ];

        foreach (var recipe in recipes)
        {
            recipe.Should().Contain("font-semibold").And.Contain("leading-5");
            recipe.Should().NotContain("font-medium").And.NotContain("tracking-wide");
        }
    }

    [Fact]
    public void BadgeRecipes_AreTwelvePixelSemibold()
    {
        Tailwind.Theme.Badge.PRIMARY.Should().Contain("text-xs font-semibold");
        Tailwind.Theme.Badge.PRIMARY.Should().NotContain("tracking-wide");
    }

    [Fact]
    public async Task DialogButtons_KeepTheirCase()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = Render<MaviDialog>();

        await cut.InvokeAsync(() => cut.Instance.Display("Title"));

        var buttons = cut.FindAll("button").Where(b => b.TextContent.Trim() is "Confirm" or "Cancel").ToList();
        buttons.Should().HaveCount(2);
        buttons.Should().OnlyContain(b => !b.ClassList.Contains("uppercase"));
    }

    [Fact]
    public void ErrorHandlerButton_KeepsItsCase()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = Render<MaviErrorHandler>(p => p
            .AddChildContent<ThrowingChild>());

        cut.Find("button").ClassList.Should().NotContain("uppercase");
    }

    private class ThrowingChild : ComponentBase
    {
        protected override void OnInitialized() => throw new InvalidOperationException("boom");
    }
}
