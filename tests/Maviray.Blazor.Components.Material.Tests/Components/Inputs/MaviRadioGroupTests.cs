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
        // A parent that ignores the new value and re-renders with the old one keeps the old item checked.
        var cut = Render<MaviRadioGroup<string>>(p => p
            .Add(x => x.Value, "a")
            .Add(x => x.ValueChanged, _ => { })
            .AddChildContent(Items));

        cut.FindAll("input")[1].Change(true);
        cut.Instance.Value.Should().Be("a", "the group reports the click but never writes its own Value parameter");
        cut.Render(p => p
            .Add(x => x.Value, "a")
            .Add(x => x.ValueChanged, _ => { })
            .AddChildContent(Items));

        cut.Instance.Value.Should().Be("a");
        cut.FindAll("input").Select(i => i.HasAttribute("checked")).Should().Equal(true, false);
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
