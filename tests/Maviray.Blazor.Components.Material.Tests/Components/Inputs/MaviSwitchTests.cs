using System.Linq.Expressions;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The switch is one native checkbox with <c>role="switch"</c>: the only focusable element, named by its
///     label. The track and thumb are decoration that reads the input's state.
/// </summary>
public class MaviSwitchTests : ComponentTestBase
{
    private const string SWITCH_ID = "notify";

    private readonly SwitchModel _model = new();

    public MaviSwitchTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public static TheoryData<ThemeColorScheme> Schemes => new(Enum.GetValues<ThemeColorScheme>());

    [Fact]
    public void Switch_IsOneCheckboxWithSwitchRole()
    {
        var cut = RenderSwitch(p => p.Add(x => x.Id, SWITCH_ID).Add(x => x.Label, "Notify me"));

        var input = cut.Find("input");
        input.GetAttribute("type").Should().Be("checkbox");
        input.GetAttribute("role").Should().Be("switch");
        cut.FindAll("input").Should().ContainSingle();
        cut.FindAll("[tabindex],button,a[href],select,textarea,[contenteditable]").Should().BeEmpty();

        var track = cut.Find("[aria-hidden=true]");
        track.HasAttribute("tabindex").Should().BeFalse();
        track.Attributes.Select(a => a.Name).Should().NotContain(name => name.StartsWith("blazor:on"));
        track.Attributes.Select(a => a.Name).Should().NotContain("aria-checked");
    }

    [Fact]
    public void Label_IsForInput()
    {
        var cut = RenderSwitch(p => p.Add(x => x.Id, SWITCH_ID).Add(x => x.Label, "Notify me"));

        var label = cut.Find($"label[for={SWITCH_ID}]");
        label.TextContent.Should().Contain("Notify me");
        cut.Find("input").Id.Should().Be(SWITCH_ID);
    }

    [Fact]
    public void Change_UpdatesBoundValue()
    {
        var value = false;
        var cut = Render<MaviSwitch>(p => p.Bind(x => x.Value, value, v => value = v));

        cut.Find("input").Change(true);

        value.Should().BeTrue();
        cut.Find("input").HasAttribute("checked").Should().BeTrue();

        cut.Find("input").Change(false);

        value.Should().BeFalse();
    }

    [Fact]
    public void BindWithAfterCallback_RendersAndRunsTheCallbackOnChange()
    {
        // What `@bind-Value` with `@bind-Value:after` compiles to: Value, ValueChanged and a ValueExpression,
        // where ValueChanged stores the value and then runs the callback. Without the expression InputBase throws.
        var value = false;
        var seenInAfter = new List<bool>();
        var cut = Render<MaviSwitch>(p => p.Bind(x => x.Value, value, v =>
        {
            value = v;
            seenInAfter.Add(value);
        }));

        cut.Find("input").Change(true);

        seenInAfter.Should().Equal(true);
    }

    [Fact]
    public void DescribedBy_ListsRenderedParts()
    {
        var plain = RenderSwitch(p => p.Add(x => x.Id, SWITCH_ID));
        plain.Find("input").HasAttribute("aria-describedby").Should().BeFalse();

        var withHelper = RenderSwitch(p => p.Add(x => x.Id, SWITCH_ID).Add(x => x.HelperText, "Sent by email"));
        withHelper.Find("input").GetAttribute("aria-describedby").Should().Be($"{SWITCH_ID}-helper");
        withHelper.Find($"#{SWITCH_ID}-helper").TextContent.Should().Contain("Sent by email");

        var hidden = RenderSwitch(p => p
            .Add(x => x.Id, SWITCH_ID)
            .Add(x => x.HelperText, "Sent by email")
            .Add(x => x.DisplayHelperText, false));
        hidden.Find("input").HasAttribute("aria-describedby").Should().BeFalse();
        hidden.FindAll($"#{SWITCH_ID}-helper").Should().BeEmpty();

        var editContext = new EditContext(_model);
        new ValidationMessageStore(editContext).Add(editContext.Field(nameof(SwitchModel.Notify)), "Must be on");
        var errored = Render<MaviSwitch>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Id, SWITCH_ID)
            .Add(x => x.HelperText, "Sent by email")
            .Add(x => x.Value, _model.Notify)
            .Add(x => x.ValueExpression, () => _model.Notify));
        errored.Find("input").GetAttribute("aria-describedby").Should().Be($"{SWITCH_ID}-error");
        errored.Find("input").GetAttribute("aria-invalid").Should().Be("true");
        errored.Find($"#{SWITCH_ID}-error").TextContent.Should().Contain("Must be on");
        errored.FindAll($"#{SWITCH_ID}-helper").Should().BeEmpty();
    }

    [Fact]
    public void OffTrack_HasNeutralBorder()
    {
        var cut = RenderSwitch(p => p.Add(x => x.Value, false));

        var track = cut.Find("[aria-hidden=true]");
        track.ClassList.Should().Contain("border-2").And.Contain("border-(--theme-default-eight)").And.Contain("bg-(--color-white)");
        cut.Find("[aria-hidden=true] > div").ClassList.Should().Contain("bg-(--theme-default-eight)");
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void On_UsesFill(ThemeColorScheme scheme)
    {
        var roleClasses = ThemeRoleClasses.For(scheme);

        var cut = RenderSwitch(p => p.Add(x => x.Value, true).Add(x => x.ThemeColorScheme, scheme));

        cut.Find("[aria-hidden=true]").ClassList.Should().Contain(roleClasses.Fill);
        cut.Find("[aria-hidden=true] > div").ClassList.Should().Contain(roleClasses.MarkBg);
    }

    // The thumb is a non-text state indicator (3:1). The roles whose on color is near-black for 4.5:1 text
    // (Warning, Accent, Light) draw it in dark grey instead.
    [Theory]
    [InlineData(ThemeColorScheme.Warning)]
    [InlineData(ThemeColorScheme.Accent)]
    [InlineData(ThemeColorScheme.Light)]
    public void On_DarkOnRoles_DrawADarkGreyThumb(ThemeColorScheme scheme)
    {
        var role = scheme.ToString().ToLowerInvariant();

        var cut = RenderSwitch(p => p.Add(x => x.Value, true).Add(x => x.ThemeColorScheme, scheme));

        var thumb = cut.Find("[aria-hidden=true] > div");
        thumb.ClassList.Should().Contain("bg-(--theme-dark-seven)");
        thumb.ClassName.Should().NotContain($"--theme-on-{role}").And.NotContain("dark-nine");
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void OnThumb_MeetsNonTextContrastOnTheFill(ThemeColorScheme scheme)
    {
        var role = scheme.ToString().ToLowerInvariant();

        var cut = RenderSwitch(p => p.Add(x => x.Value, true).Add(x => x.ThemeColorScheme, scheme));

        var thumb = ThemeVariables.ResolveHex(ThemeVariables.InClass(cut.Find("[aria-hidden=true] > div").ClassList, "bg"));
        ContrastRatio.Between(thumb, ThemeVariables.ResolveHex($"--theme-{role}-fill")).Should().BeGreaterThanOrEqualTo(3.0);
        ContrastRatio.Between(thumb, ThemeVariables.ResolveHex($"--theme-{role}-fill-hover")).Should().BeGreaterThanOrEqualTo(3.0);
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void DisabledOnThumb_StaysWhite(ThemeColorScheme scheme)
    {
        var cut = RenderSwitch(p => p.Add(x => x.Value, true).Add(x => x.Disabled, true).Add(x => x.ThemeColorScheme, scheme));

        cut.Find("[aria-hidden=true] > div").ClassList.Should().Contain("bg-(--color-white)");
    }

    [Fact]
    public void Track_DrawsFocusOutline()
    {
        var cut = RenderSwitch();

        cut.Find("input").ClassList.Should().Contain("peer").And.Contain("sr-only");
        cut.Find("[aria-hidden=true]").ClassList.Should()
            .Contain("peer-focus-visible:outline-2")
            .And.Contain("peer-focus-visible:outline-offset-2")
            .And.Contain("peer-focus-visible:outline-(--mavi-focus-color,var(--mavi-focus-default))");
        LibraryStylesheet.Minified().Should().Contain(LibraryStylesheet.ClassSelector("peer-focus-visible:outline-(--mavi-focus-color,var(--mavi-focus-default))"));
    }

    // sr-only positions the native input absolutely. Without a positioned label it is placed against an ancestor
    // outside the scrolling area that holds it, and focusing it scrolls the whole page out of view.
    [Fact]
    public void HiddenInput_IsPositionedByItsLabel()
    {
        var cut = RenderSwitch();

        cut.Find("input").ParentElement!.ClassList.Should().Contain("relative");
        LibraryStylesheet.Minified().Should().Contain(LibraryStylesheet.ClassSelector("relative"));
    }

    [Fact]
    public void HasNoStatusChangeCallback()
    {
        typeof(MaviSwitch).GetProperty("SwitchStatusChange").Should().BeNull();
        typeof(MaviSwitch).Assembly.GetTypes().Should().NotContain(t => t.Name == "MaviToggle");
    }

    [Fact]
    public void UsesRoleTokensOnly()
    {
        foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
        {
            foreach (var value in new[] { true, false })
            {
                var cut = RenderSwitch(p => p
                    .Add(x => x.Label, "Notify me")
                    .Add(x => x.HelperText, "Sent by email")
                    .Add(x => x.Value, value)
                    .Add(x => x.ThemeColorScheme, scheme));

                RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup);
            }
        }
    }

    [Fact]
    public void Disabled_IgnoresKeys()
    {
        var value = false;
        var raised = 0;
        var cut = RenderSwitch(p => p
            .Add(x => x.Disabled, true)
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, v =>
            {
                value = v;
                raised++;
            }));

        var input = cut.Find("input");
        input.HasAttribute("disabled").Should().BeTrue();

        // Space and click are the browser's: a disabled checkbox gets neither, and nothing in the markup listens for them.
        cut.FindAll("*").SelectMany(e => e.Attributes).Select(a => a.Name)
            .Should().NotContain(["blazor:onkeydown", "blazor:onclick"]);

        input.Change(true);

        value.Should().BeFalse();
        raised.Should().Be(0);
    }

    // InputBase needs a ValueExpression, which @bind-Value supplies in an app.
    private IRenderedComponent<MaviSwitch> RenderSwitch(Action<ComponentParameterCollectionBuilder<MaviSwitch>>? configure = null)
    {
        Action<ComponentParameterCollectionBuilder<MaviSwitch>> parameters = p =>
        {
            configure?.Invoke(p);
            p.TryAdd(nameof(MaviSwitch.ValueExpression), (Expression<Func<bool>>)(() => _model.Notify));
        };

        return Render(parameters);
    }

    private sealed class SwitchModel
    {
        public bool Notify { get; set; }
    }
}
