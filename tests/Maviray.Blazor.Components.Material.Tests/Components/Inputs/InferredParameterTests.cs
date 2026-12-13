using System.ComponentModel.DataAnnotations;
using Maviray.Blazor.Components.Core.Constants;
using Maviray.Blazor.Components.Core.Enums;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     A field fills its label, required asterisk, button label, length limit, input type and enum options
///     from the model or its own defaults without writing its parameters: the parameters keep what the app
///     set, and what the field shows survives the parent rendering again.
/// </summary>
public class InferredParameterTests : ComponentTestBase
{
    private readonly ContactModel _model = new();

    public InferredParameterTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public static TheoryData<string, string> FieldLabels => new()
    {
        { "string", "Email" },
        { "textarea", "Message" },
        { "number", "Quantity" },
        { "date", "Due date" },
        { "dropdown", "Fruit" },
        { "multiselect", "Tags" },
        { "autocomplete", "City" }
    };

    public static TheoryData<string> FieldKinds => ["string", "textarea", "number", "date", "dropdown", "multiselect", "autocomplete"];

    public static TheoryData<string> LengthLimitedKinds => ["string", "textarea", "autocomplete"];

    [Theory]
    [MemberData(nameof(FieldLabels))]
    public void InferredLabel_SurvivesParentRerender(string kind, string label)
    {
        var field = RenderField(kind);

        field.RenderParentAgain();

        field.Cut.Find("label").TextContent.Replace("*", string.Empty).Trim().Should().Be(label);
        field.Label().Should().BeEmpty("the field shows the inferred label without writing Label");
    }

    [Theory]
    [MemberData(nameof(FieldKinds))]
    public void InferredRequired_SurvivesParentRerender(string kind)
    {
        var field = RenderField(kind);

        field.RenderParentAgain();

        field.Cut.Find("label span").TextContent.Should().Be("*");
        field.Required().Should().BeFalse("the field shows the inferred asterisk without writing Required");
    }

    [Fact]
    public void AutoCompleteButtonLabel_DefaultsToSearch()
    {
        var cut = Render<MaviAutoComplete<string>>(p => p
            .Add(x => x.Value, _model.Town)
            .Add(x => x.ValueExpression, () => _model.Town!)
            .Add(x => x.OnSearch, _ => Task.FromResult<IEnumerable<string>>([])));

        cut.Render(p => p.Add(x => x.Value, _model.Town));

        cut.Find("button").GetAttribute("aria-label").Should().Be("Search");
        cut.Instance.ButtonLabel.Should().BeNull();
    }

    [Fact]
    public void ExplicitButtonLabel_WinsOverTheDefault()
    {
        var cut = Render<MaviAutoComplete<string>>(p => p
            .Add(x => x.Value, _model.Town)
            .Add(x => x.ValueExpression, () => _model.Town!)
            .Add(x => x.OnSearch, _ => Task.FromResult<IEnumerable<string>>([]))
            .Add(x => x.ButtonLabel, "Find a city"));

        cut.Find("button").GetAttribute("aria-label").Should().Be("Find a city");
    }

    [Theory]
    [MemberData(nameof(LengthLimitedKinds))]
    public void InferredMaxLength_DoesNotWriteMaxLength(string kind)
    {
        var field = RenderField(kind);

        field.RenderParentAgain();

        field.Cut.Find("#field").GetAttribute("maxlength").Should().Be("40");
        field.MaxLength!().Should().Be(FormatConstants.DEFAULT_MAX_STRING_INPUT_LIMIT);
    }

    [Fact]
    public void InferredInputType_DoesNotWriteStringInputType()
    {
        var cut = Render<MaviInputString>(p => p
            .Add(x => x.Value, _model.Address)
            .Add(x => x.ValueExpression, () => _model.Address!));

        cut.Render(p => p.Add(x => x.Value, _model.Address));

        cut.Find("input").GetAttribute("type").Should().Be("email");
        cut.Instance.StringInputType.Should().Be(StringInputType.Text);
    }

    [Fact]
    public void DropdownEnumOptions_DoNotWriteItems()
    {
        var cut = Render<MaviDropdown<Shade, Shade>>(p => p
            .Add(x => x.Value, _model.Colour)
            .Add(x => x.ValueExpression, () => _model.Colour));

        cut.Render(p => p.Add(x => x.Value, _model.Colour));
        cut.Find("[role=combobox]").Click();

        cut.FindAll("[role=option]").Select(o => o.TextContent.Trim()).Should().Contain(["Light", "Dark"]);
        cut.Instance.Items.Should().BeNull();
    }

    [Fact]
    public void MultiSelectEnumOptions_DoNotWriteItems()
    {
        var cut = Render<MaviMultiSelect<Shade, Shade>>(p => p
            .Add(x => x.Value, _model.Colours)
            .Add(x => x.ValueExpression, () => _model.Colours!));

        cut.Render(p => p.Add(x => x.Value, _model.Colours));
        cut.Find("[role=combobox]").Click();

        cut.FindAll("[role=option]").Select(o => o.TextContent.Trim()).Should().Contain(["Light", "Dark"]);
        cut.Instance.Items.Should().BeNull();
    }

    private RenderedField RenderField(string kind)
    {
        switch (kind)
        {
            case "string":
                var text = Render<MaviInputString>(p => p
                    .Add(x => x.Id, "field")
                    .Add(x => x.Value, _model.Address)
                    .Add(x => x.ValueExpression, () => _model.Address!));
                return new(text, () => text.Render(p => p.Add(x => x.Value, _model.Address)),
                    () => text.Instance.Label, () => text.Instance.Required, () => text.Instance.MaxLength);
            case "textarea":
                var area = Render<MaviTextArea>(p => p
                    .Add(x => x.Id, "field")
                    .Add(x => x.Value, _model.Body)
                    .Add(x => x.ValueExpression, () => _model.Body!));
                return new(area, () => area.Render(p => p.Add(x => x.Value, _model.Body)),
                    () => area.Instance.Label, () => area.Instance.Required, () => area.Instance.MaxLength);
            case "number":
                var number = Render<MaviInputNumber<int?>>(p => p
                    .Add(x => x.Value, _model.Amount)
                    .Add(x => x.ValueExpression, () => _model.Amount));
                return new(number, () => number.Render(p => p.Add(x => x.Value, _model.Amount)),
                    () => number.Instance.Label, () => number.Instance.Required);
            case "date":
                var date = Render<MaviInputDate<DateTime?>>(p => p
                    .Add(x => x.Value, _model.Deadline)
                    .Add(x => x.ValueExpression, () => _model.Deadline));
                return new(date, () => date.Render(p => p.Add(x => x.Value, _model.Deadline)),
                    () => date.Instance.Label, () => date.Instance.Required);
            case "dropdown":
                var dropdown = Render<MaviDropdown<string, string>>(p => p
                    .Add(x => x.Value, _model.Choice)
                    .Add(x => x.ValueExpression, () => _model.Choice!)
                    .Add(x => x.Items, ["apple", "banana"]));
                return new(dropdown, () => dropdown.Render(p => p.Add(x => x.Value, _model.Choice)),
                    () => dropdown.Instance.Label, () => dropdown.Instance.Required);
            case "multiselect":
                var multiSelect = Render<MaviMultiSelect<string, string>>(p => p
                    .Add(x => x.Value, _model.Labels)
                    .Add(x => x.ValueExpression, () => _model.Labels!)
                    .Add(x => x.Items, ["apple", "banana"]));
                return new(multiSelect, () => multiSelect.Render(p => p.Add(x => x.Value, _model.Labels)),
                    () => multiSelect.Instance.Label, () => multiSelect.Instance.Required);
            case "autocomplete":
                var autoComplete = Render<MaviAutoComplete<string>>(p => p
                    .Add(x => x.Id, "field")
                    .Add(x => x.Value, _model.Town)
                    .Add(x => x.ValueExpression, () => _model.Town!)
                    .Add(x => x.OnSearch, _ => Task.FromResult<IEnumerable<string>>([])));
                return new(autoComplete, () => autoComplete.Render(p => p.Add(x => x.Value, _model.Town)),
                    () => autoComplete.Instance.Label, () => autoComplete.Instance.Required, () => autoComplete.Instance.MaxLength);
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }
    }

    private sealed record RenderedField(
        IRenderedComponent<IComponent> Cut,
        Action RenderParentAgain,
        Func<string> Label,
        Func<bool> Required,
        Func<int>? MaxLength = null);

    private enum Shade
    {
        Light,
        Dark
    }

    // The property names differ from the display names, so a label can only come from [Display].
    private sealed class ContactModel
    {
        [Display(Name = "Email")]
        [Required]
        [StringLength(40)]
        [DataType(DataType.EmailAddress)]
        public string? Address { get; }

        [Display(Name = "Message")]
        [Required]
        [StringLength(40)]
        public string? Body { get; }

        [Display(Name = "Quantity")]
        [Required]
        public int? Amount { get; }

        [Display(Name = "Due date")]
        [Required]
        public DateTime? Deadline { get; }

        [Display(Name = "Fruit")]
        [Required]
        public string? Choice { get; }

        [Display(Name = "Tags")]
        [Required]
        public List<string>? Labels { get; }

        [Display(Name = "City")]
        [Required]
        [MaxLength(40)]
        public string? Town { get; }

        public Shade Colour { get; }

        public List<Shade>? Colours { get; }
    }
}
