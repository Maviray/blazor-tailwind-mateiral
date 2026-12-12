using System.Linq.Expressions;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>The checkbox is one native checkbox; the drawn box reads its state and takes the role colors.</summary>
public class MaviCheckboxTests : ComponentTestBase
{
    private const string CHECKBOX_ID = "terms";

    private readonly CheckboxModel _model = new();

    public MaviCheckboxTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public static TheoryData<ThemeColorScheme> Schemes => new(Enum.GetValues<ThemeColorScheme>());

    [Fact]
    public void Checkbox_DescribedBy_ListsRenderedParts()
    {
        var plain = RenderCheckbox(p => p.Add(x => x.Id, CHECKBOX_ID));
        plain.Find("input").HasAttribute("aria-describedby").Should().BeFalse();

        var withHelper = RenderCheckbox(p => p.Add(x => x.Id, CHECKBOX_ID).Add(x => x.HelperText, "Required"));
        withHelper.Find("input").GetAttribute("aria-describedby").Should().Be($"{CHECKBOX_ID}-helper");
        withHelper.Find($"#{CHECKBOX_ID}-helper").TextContent.Should().Contain("Required");

        var hidden = RenderCheckbox(p => p
            .Add(x => x.Id, CHECKBOX_ID)
            .Add(x => x.HelperText, "Required")
            .Add(x => x.DisplayHelperText, false));
        hidden.Find("input").HasAttribute("aria-describedby").Should().BeFalse();
        hidden.FindAll($"#{CHECKBOX_ID}-helper").Should().BeEmpty();

        var editContext = new EditContext(_model);
        new ValidationMessageStore(editContext).Add(editContext.Field(nameof(CheckboxModel.Accepted)), "Must be accepted");
        var errored = Render<MaviCheckbox>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Id, CHECKBOX_ID)
            .Add(x => x.HelperText, "Required")
            .Add(x => x.Value, _model.Accepted)
            .Add(x => x.ValueExpression, () => _model.Accepted));
        errored.Find("input").GetAttribute("aria-describedby").Should().Be($"{CHECKBOX_ID}-error");
        errored.Find($"#{CHECKBOX_ID}-error").TextContent.Should().Contain("Must be accepted");
        errored.FindAll($"#{CHECKBOX_ID}-helper").Should().BeEmpty();
    }

    [Fact]
    public void Checkbox_Unchecked_HasNeutralBorder()
    {
        var cut = RenderCheckbox(p => p.Add(x => x.Value, false));

        cut.Find("input + div").ClassList.Should().Contain("border-2").And.Contain("border-(--theme-default-eight)");
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void Checkbox_Checked_UsesFill(ThemeColorScheme scheme)
    {
        var roleClasses = ThemeRoleClasses.For(scheme);

        var cut = RenderCheckbox(p => p.Add(x => x.Value, true).Add(x => x.ThemeColorScheme, scheme));

        cut.Find("input + div").ClassList.Should().Contain(roleClasses.Fill).And.Contain(roleClasses.FillBorder).And.Contain(roleClasses.OnFill);
    }

    [Fact]
    public void Checkbox_DrawsFocusOutline()
    {
        var cut = RenderCheckbox();

        cut.Find("input").ClassList.Should().Contain("peer").And.Contain("sr-only");
        cut.Find("input + div").ClassList.Should()
            .Contain("peer-focus-visible:outline-2")
            .And.Contain("peer-focus-visible:outline-offset-2")
            .And.Contain("peer-focus-visible:outline-(--mavi-focus-color,var(--mavi-focus-default))")
            .And.NotContain(c => c.StartsWith("peer-focus-visible:ring"));
        LibraryStylesheet.Minified().Should().Contain(LibraryStylesheet.ClassSelector("peer-focus-visible:outline-(--mavi-focus-color,var(--mavi-focus-default))"));
    }

    [Fact]
    public void Checkbox_HasNoStatusChangeCallback()
    {
        typeof(MaviCheckbox).GetProperty("CheckBoxStatusChange").Should().BeNull();
        typeof(MaviCheckbox).Assembly.GetTypes().Should().NotContain(t => t.Name == "MaviRadioButton");
    }

    [Fact]
    public void Change_UpdatesBoundValueOnce()
    {
        var raised = new List<bool>();
        var cut = Render<MaviCheckbox>(p => p.Bind(x => x.Value, false, v => raised.Add(v)));

        cut.Find("input").Change(true);

        raised.Should().Equal(true);
    }

    [Fact]
    public void UsesRoleTokensOnly()
    {
        foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
        {
            foreach (var value in new[] { true, false })
            {
                var cut = RenderCheckbox(p => p
                    .Add(x => x.Label, "Accept")
                    .Add(x => x.Required, true)
                    .Add(x => x.HelperText, "Required")
                    .Add(x => x.Value, value)
                    .Add(x => x.ThemeColorScheme, scheme));

                RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup);
            }
        }
    }

    // InputBase needs a ValueExpression, which @bind-Value supplies in an app.
    private IRenderedComponent<MaviCheckbox> RenderCheckbox(Action<ComponentParameterCollectionBuilder<MaviCheckbox>>? configure = null)
    {
        Action<ComponentParameterCollectionBuilder<MaviCheckbox>> parameters = p =>
        {
            configure?.Invoke(p);
            p.TryAdd(nameof(MaviCheckbox.ValueExpression), (Expression<Func<bool>>)(() => _model.Accepted));
        };

        return Render(parameters);
    }

    private sealed class CheckboxModel
    {
        public bool Accepted { get; set; }
    }
}
