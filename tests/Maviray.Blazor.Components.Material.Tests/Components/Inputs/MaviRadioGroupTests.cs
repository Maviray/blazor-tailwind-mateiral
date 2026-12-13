using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components;
using Maviray.Blazor.Components.Material.Components.Inputs;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

public class MaviRadioGroupTests : ComponentTestBase
{
    public static TheoryData<ThemeColorScheme> Schemes => new(Enum.GetValues<ThemeColorScheme>());

    [Fact]
    public void RadioGroup_BindValue_Works()
    {
        string? bound = "a";
        var cut = Render<MaviRadioGroup<string>>(p => p
            .Bind(x => x.Value, "a", v => bound = v)
            .AddChildContent(Items));

        cut.FindAll("input")[1].Change(true);

        bound.Should().Be("b");
    }

    [Fact]
    public void RadioGroup_Unbound_ShowsClickedItem()
    {
        var cut = Render<MaviRadioGroup<string>>(p => p.AddChildContent(Items));

        cut.FindAll("input")[1].Change(true);

        cut.FindAll("input").Select(i => i.HasAttribute("checked")).Should().Equal(false, true);
    }

    [Fact]
    public void RadioGroup_NeverWritesValue()
    {
        // The group reports the click and shows it, but Value stays what the parent passed, through the parent's next
        // render too. A render that passes the same Value is not a new value, so the click stays shown.
        var reported = new List<string?>();
        var cut = Render<MaviRadioGroup<string>>(p => p
            .Add(x => x.Value, "a")
            .Add(x => x.ValueChanged, v => reported.Add(v))
            .AddChildContent(Items));

        cut.FindAll("input")[1].Change(true);
        cut.Instance.Value.Should().Be("a", "the group reports the click but never writes its own Value parameter");
        cut.Render(p => p
            .Add(x => x.Value, "a")
            .Add(x => x.ValueChanged, v => reported.Add(v))
            .AddChildContent(Items));

        reported.Should().Equal("b");
        cut.Instance.Value.Should().Be("a");
        cut.FindAll("input").Select(i => i.HasAttribute("checked")).Should().Equal(false, true);
    }

    // An unbound group, or one with only a ValueChanged handler, keeps the clicked item when its parent renders
    // again after the callback.
    [Fact]
    public void RadioGroup_WithoutValue_KeepsTheClickedItemAcrossParentRenders()
    {
        string? chosen = null;
        var cut = Render<MaviRadioGroup<string>>(p => p
            .Add(x => x.ValueChanged, v => chosen = v)
            .AddChildContent(Items));

        cut.FindAll("input")[1].Change(true);
        cut.Render(p => p
            .Add(x => x.ValueChanged, v => chosen = v)
            .AddChildContent(Items));

        chosen.Should().Be("b");
        cut.FindAll("input").Select(i => i.HasAttribute("checked")).Should().Equal(false, true);
    }

    // A parent that passes a new Value wins over the click, as a bound parent that resets its field does.
    [Fact]
    public void RadioGroup_NewValueFromTheParent_ReplacesTheClickedItem()
    {
        string? bound = "a";
        var cut = Render<MaviRadioGroup<string>>(p => p
            .Bind(x => x.Value, bound, v => bound = v)
            .AddChildContent(Items));

        cut.FindAll("input")[1].Change(true);
        cut.Render(p => p.Bind(x => x.Value, bound, v => bound = v).AddChildContent(Items));
        cut.FindAll("input").Select(i => i.HasAttribute("checked")).Should().Equal(false, true);

        bound = "a";
        cut.Render(p => p.Bind(x => x.Value, bound, v => bound = v).AddChildContent(Items));

        cut.FindAll("input").Select(i => i.HasAttribute("checked")).Should().Equal(true, false);
    }

    [Fact]
    public void StandaloneItem_WithoutValue_StaysCheckedAcrossParentRenders()
    {
        string? chosen = null;
        var cut = Render<MaviRadioGroupItem<string>>(p => p
            .Add(x => x.OptionValue, "a")
            .Add(x => x.ValueChanged, v => chosen = v));

        cut.Find("input").Change(true);
        cut.Render(p => p
            .Add(x => x.OptionValue, "a")
            .Add(x => x.ValueChanged, v => chosen = v));

        chosen.Should().Be("a");
        cut.Find("input").HasAttribute("checked").Should().BeTrue();
    }

    [Fact]
    public void StandaloneItem_NewValueFromTheParent_ReplacesTheClick()
    {
        var cut = Render<MaviRadioGroupItem<string>>(p => p
            .Add(x => x.OptionValue, "a")
            .Add(x => x.Value, "b")
            .Add(x => x.ValueChanged, _ => { }));

        cut.Find("input").Change(true);
        cut.Find("input").HasAttribute("checked").Should().BeTrue("the click shows");

        cut.Render(p => p
            .Add(x => x.OptionValue, "a")
            .Add(x => x.Value, "c")
            .Add(x => x.ValueChanged, _ => { }));

        cut.Find("input").HasAttribute("checked").Should().BeFalse("the parent's new value wins");
    }

    [Fact]
    public void RadioGroup_ValueChanged_IsPlainCallback()
    {
        typeof(MaviRadioGroup<string>).GetProperty(nameof(MaviRadioGroup<string>.ValueChanged))!.PropertyType
            .Should().Be(typeof(EventCallback<string?>));
    }

    [Fact]
    public void RadioItem_Ring_HasNeutralBorder()
    {
        var cut = Render<MaviRadioGroup<string>>(p => p.Add(x => x.Value, "a").AddChildContent(Items));

        var unselected = cut.FindAll("input + div")[1];
        unselected.ClassList.Should().Contain("border-2").And.Contain("border-(--theme-default-eight)");
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void RadioItem_Selected_UsesFill(ThemeColorScheme scheme)
    {
        var roleClasses = ThemeRoleClasses.For(scheme);

        var cut = Render<MaviRadioGroup<string>>(p => p
            .Add(x => x.Value, "a")
            .Add(x => x.ThemeColorScheme, scheme)
            .AddChildContent(Items));

        var selected = cut.FindAll("input + div")[0];
        selected.ClassList.Should().Contain(roleClasses.FillBorder).And.NotContain("border-(--theme-default-eight)");
        selected.QuerySelector("div")!.ClassList.Should().Contain(roleClasses.Fill);
    }

    [Fact]
    public void RadioItem_DrawsFocusOutline()
    {
        var cut = Render<MaviRadioGroup<string>>(p => p.Add(x => x.Value, "a").AddChildContent(Items));

        cut.Find("input").ClassList.Should().Contain("peer").And.Contain("sr-only");
        cut.Find("input + div").ClassList.Should()
            .Contain("peer-focus-visible:outline-2")
            .And.Contain("peer-focus-visible:outline-offset-2")
            .And.Contain("peer-focus-visible:outline-(--mavi-focus-color,var(--mavi-focus-default))")
            .And.NotContain(c => c.StartsWith("peer-focus-visible:ring"));
    }

    // sr-only positions the native input absolutely. Without a positioned label it is placed against an ancestor
    // outside the scrolling area that holds it, and focusing it scrolls the whole page out of view.
    [Fact]
    public void RadioItem_HiddenInput_IsPositionedByItsLabel()
    {
        var cut = Render<MaviRadioGroup<string>>(p => p.Add(x => x.Value, "a").AddChildContent(Items));

        cut.FindAll("input").Select(i => i.ParentElement!.ClassList.Contains("relative")).Should().Equal(true, true);
        LibraryStylesheet.Minified().Should().Contain(LibraryStylesheet.ClassSelector("relative"));
    }

    [Fact]
    public void UsesRoleTokensOnly()
    {
        foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
        {
            var cut = Render<MaviRadioGroup<string>>(p => p
                .Add(x => x.Value, "a")
                .Add(x => x.HelperText, "Pick one")
                .Add(x => x.ThemeColorScheme, scheme)
                .AddChildContent(Items));

            RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup);
        }
    }

    private static readonly RenderFragment Items = builder =>
    {
        foreach (var option in new[] { "a", "b" })
        {
            builder.OpenComponent<MaviRadioGroupItem<string>>(0);
            builder.AddAttribute(1, nameof(MaviRadioGroupItem<string>.OptionValue), option);
            builder.AddAttribute(2, nameof(MaviRadioGroupItem<string>.Label), $"Option {option}");
            builder.CloseComponent();
        }
    };
}
