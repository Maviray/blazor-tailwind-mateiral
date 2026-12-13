using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq.Expressions;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     <c>MaviInputNumber&lt;TValue&gt;</c> serves short, int, long, float, double and decimal, and their
///     nullables, with one set of rules: integers use a native number input, fractional types a text
///     input; out-of-range values fail validation for every type; a non-nullable 0 shows "0".
/// </summary>
public class MaviInputNumberTests : ComponentTestBase
{
    private readonly NumbersModel _numbers = new();
    private readonly RangeModel _ranges = new();
    private readonly SmallNumbersModel _smallNumbers = new();

    [Fact]
    public void Renders_NumberInput_WithBoundValue()
    {
        var value = 42;

        var cut = Render<MaviInputNumber<int>>(parameters => parameters
            .Bind(p => p.Value, value, newValue => value = newValue));

        var input = cut.Find("input");

        input.GetAttribute("type").Should().Be("number");
        input.GetAttribute("value").Should().Be("42");
    }

    [Theory]
    [InlineData("short", "12")]
    [InlineData("short?", "12")]
    [InlineData("int", "12")]
    [InlineData("int?", "12")]
    [InlineData("long", "12")]
    [InlineData("long?", "12")]
    [InlineData("float", "1.5")]
    [InlineData("float?", "1.5")]
    [InlineData("double", "1.5")]
    [InlineData("double?", "1.5")]
    [InlineData("decimal", "1.5")]
    [InlineData("decimal?", "1.5")]
    public void Binds_EveryNumericType(string kind, string text)
    {
        using var _ = new CultureScope("en-US", "en-US");

        var bound = kind switch
        {
            "short" => CommitText<short>(text),
            "short?" => CommitText<short?>(text),
            "int" => CommitText<int>(text),
            "int?" => CommitText<int?>(text),
            "long" => CommitText<long>(text),
            "long?" => CommitText<long?>(text),
            "float" => CommitText<float>(text),
            "float?" => CommitText<float?>(text),
            "double" => CommitText<double>(text),
            "double?" => CommitText<double?>(text),
            "decimal" => CommitText<decimal>(text),
            "decimal?" => CommitText<decimal?>(text),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        Convert.ToString(bound, CultureInfo.InvariantCulture).Should().Be(text);
    }

    [Fact]
    public void NonNullableZero_ShowsZero()
    {
        var cut = Render<MaviInputNumber<int>>(p => p.Bind(x => x.Value, 0, _ => { }));

        cut.Find("input").GetAttribute("value").Should().Be("0");
    }

    [Fact]
    public void NullableNull_ShowsEmpty()
    {
        var cut = Render<MaviInputNumber<int?>>(p => p.Bind(x => x.Value, null, _ => { }));

        cut.Find("input").GetAttribute("value").Should().BeNullOrEmpty();
    }

    [Theory]
    [InlineData("short")]
    [InlineData("short?")]
    [InlineData("int")]
    [InlineData("int?")]
    [InlineData("long")]
    [InlineData("long?")]
    [InlineData("float")]
    [InlineData("float?")]
    [InlineData("double")]
    [InlineData("double?")]
    [InlineData("decimal")]
    [InlineData("decimal?")]
    public void OutOfRange_FailsValidation(string kind)
    {
        using var _ = new CultureScope("en-US", "en-US");
        var editContext = new EditContext(_numbers);

        var field = kind switch
        {
            "short" => CommitInForm(editContext, () => _numbers.Short, "11"),
            "short?" => CommitInForm(editContext, () => _numbers.NullableShort, "11"),
            "int" => CommitInForm(editContext, () => _numbers.Int, "11"),
            "int?" => CommitInForm(editContext, () => _numbers.NullableInt, "11"),
            "long" => CommitInForm(editContext, () => _numbers.Long, "11"),
            "long?" => CommitInForm(editContext, () => _numbers.NullableLong, "11"),
            "float" => CommitInForm(editContext, () => _numbers.Float, "11"),
            "float?" => CommitInForm(editContext, () => _numbers.NullableFloat, "11"),
            "double" => CommitInForm(editContext, () => _numbers.Double, "11"),
            "double?" => CommitInForm(editContext, () => _numbers.NullableDouble, "11"),
            "decimal" => CommitInForm(editContext, () => _numbers.Decimal, "11"),
            "decimal?" => CommitInForm(editContext, () => _numbers.NullableDecimal, "11"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        editContext.GetValidationMessages(field).Should().NotBeEmpty();
    }

    [Theory]
    [InlineData("short")]
    [InlineData("short?")]
    [InlineData("int")]
    [InlineData("int?")]
    [InlineData("long")]
    [InlineData("long?")]
    public void RangeAttribute_IsInferred(string kind)
    {
        var input = kind switch
        {
            "short" => RenderField(() => _ranges.Short),
            "short?" => RenderField(() => _ranges.NullableShort),
            "int" => RenderField(() => _ranges.Int),
            "int?" => RenderField(() => _ranges.NullableInt),
            "long" => RenderField(() => _ranges.Long),
            "long?" => RenderField(() => _ranges.NullableLong),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        input.GetAttribute("min").Should().Be("1");
        input.GetAttribute("max").Should().Be("10");
    }

    [Fact]
    public void RangeAttribute_ValidatesFractionalTypes()
    {
        using var _ = new CultureScope("en-US", "en-US");
        var editContext = new EditContext(_ranges);

        var field = CommitInForm(editContext, () => _ranges.Double, "10.5", min: null, max: null);

        editContext.GetValidationMessages(field).Should().NotBeEmpty();
    }

    [Fact]
    public void InferredValues_DoNotWriteParameters()
    {
        var cut = Render<MaviInputNumber<int>>(p => p
            .Add(x => x.Value, _ranges.Int)
            .Add(x => x.ValueExpression, () => _ranges.Int));

        cut.Find("label").TextContent.Should().Contain("Quantity");
        cut.Find("label span").TextContent.Should().Be("*");
        cut.Find("input").GetAttribute("min").Should().Be("1");

        cut.Instance.Label.Should().BeEmpty();
        cut.Instance.Required.Should().BeFalse();
        cut.Instance.Min.Should().BeNull();
        cut.Instance.Max.Should().BeNull();
    }

    [Fact]
    public void InferredValues_SurviveParentRerender()
    {
        var cut = Render<MaviInputNumber<int>>(p => p
            .Add(x => x.Value, _ranges.Int)
            .Add(x => x.ValueExpression, () => _ranges.Int)
            .Add(x => x.Label, string.Empty)
            .Add(x => x.Min, null));

        // A parent re-render passes the same explicit, empty parameters again.
        cut.Render(p => p
            .Add(x => x.Label, string.Empty)
            .Add(x => x.Min, null));

        cut.Find("label").TextContent.Should().Contain("Quantity");
        cut.Find("input").GetAttribute("min").Should().Be("1");
    }

    [Fact]
    public void ExplicitMin_WinsOverRangeAttribute()
    {
        var input = RenderField(() => _ranges.Int, min: 3m);

        input.GetAttribute("min").Should().Be("3");
        input.GetAttribute("max").Should().Be("10");
    }

    [Fact]
    public void DecimalPlaces_RoundsAwayFromZero()
    {
        var value = 0m;
        var cut = Render<MaviInputNumber<decimal>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.DecimalPlaces, 2)
            .Add(x => x.FormatCulture, CultureInfo.InvariantCulture));

        cut.Find("input").Change("1.005");

        value.Should().Be(1.01m);
    }

    [Fact]
    public void DecimalPlaces_FixesTheDisplayedDecimals()
    {
        var cut = Render<MaviInputNumber<double>>(p => p
            .Bind(x => x.Value, 1.5, _ => { })
            .Add(x => x.DecimalPlaces, 2)
            .Add(x => x.FormatCulture, CultureInfo.InvariantCulture));

        cut.Find("input").GetAttribute("value").Should().Be("1.50");
    }

    [Theory]
    [InlineData("float")]
    [InlineData("double")]
    [InlineData("decimal")]
    public void ScientificNotation_IsParsedOnlyWhenAllowed(string kind)
    {
        using var _ = new CultureScope("en-US", "en-US");

        var (rejected, accepted) = kind switch
        {
            "float" => (CommitText<float>("1.5e3"), CommitText<float>("1.5e3", allowScientificNotation: true)),
            "double" => (CommitText<double>("1.5e3"), CommitText<double>("1.5e3", allowScientificNotation: true)),
            "decimal" => (CommitText<decimal>("1.5e3"), CommitText<decimal>("1.5e3", allowScientificNotation: true)),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        Convert.ToString(rejected, CultureInfo.InvariantCulture).Should().Be("0");
        Convert.ToString(accepted, CultureInfo.InvariantCulture).Should().Be("1500");
    }

    [Theory]
    [InlineData("short")]
    [InlineData("short?")]
    [InlineData("int")]
    [InlineData("int?")]
    [InlineData("long")]
    [InlineData("long?")]
    public void IntegerTypes_UseNumberInput(string kind)
    {
        var input = RenderKind(kind);

        input.GetAttribute("type").Should().Be("number");
        input.GetAttribute("inputmode").Should().Be("numeric");
    }

    [Theory]
    [InlineData("float")]
    [InlineData("float?")]
    [InlineData("double")]
    [InlineData("double?")]
    [InlineData("decimal")]
    [InlineData("decimal?")]
    public void FractionalTypes_UseTextInputWithDecimalMode(string kind)
    {
        var input = RenderKind(kind);

        input.GetAttribute("type").Should().Be("text");
        input.GetAttribute("inputmode").Should().Be("decimal");
    }

    [Theory]
    [InlineData("short")]
    [InlineData("int")]
    [InlineData("long?")]
    public void Step_DefaultsToOneForIntegers(string kind)
    {
        RenderKind(kind).GetAttribute("step").Should().Be("1");
    }

    [Theory]
    [InlineData("float")]
    [InlineData("double?")]
    [InlineData("decimal")]
    public void Step_IsIgnoredForFractionalTypes(string kind)
    {
        RenderKind(kind).HasAttribute("step").Should().BeFalse();
    }

    [Theory]
    [InlineData("short")]
    [InlineData("int")]
    [InlineData("long")]
    public void NumericMask_ShowsFormattedTextUntilFocused(string kind)
    {
        using var _ = new CultureScope("en-US", "en-US");

        IRenderedComponent<IComponent> cut = kind switch
        {
            "short" => RenderMasked<short>(1234),
            "int" => RenderMasked(1234),
            "long" => RenderMasked(1234L),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        cut.Find("input").GetAttribute("type").Should().Be("text");
        cut.Find("input").GetAttribute("value").Should().Be("1,234");

        cut.Find("input").Focus();

        cut.Find("input").GetAttribute("type").Should().Be("number");
        cut.Find("input").GetAttribute("value").Should().Be("1234");
    }

    [Fact]
    public void UnsupportedType_Throws()
    {
        var rendering = () => Render<MaviInputNumber<string>>(p => p.Bind(x => x.Value, "1", _ => { }));

        rendering.Should().Throw<InvalidOperationException>()
            .WithMessage("*MaviInputNumber does not support System.String*");
    }

    [Fact]
    public void RejectedValue_StaysVisibleWithItsError()
    {
        var editContext = new EditContext(_numbers);
        var cut = RenderIntWithMaxTen(editContext, _ => { });

        cut.Find("input").Change("11");
        cut.Find("input").Blur();

        cut.Find("input").GetAttribute("value").Should().Be("11");
        cut.Find("input").GetAttribute("aria-invalid").Should().Be("true");
        editContext.GetValidationMessages(IntField).Should().ContainSingle().Which.Should().Contain("must not exceed 10");
    }

    [Fact]
    public void ValueSetFromOutside_DiscardsRejectedText()
    {
        var editContext = new EditContext(_numbers);
        var cut = RenderIntWithMaxTen(editContext, _ => { });
        cut.Find("input").Change("11");

        cut.Render(p => p.Add(x => x.Value, 3));

        cut.Find("input").GetAttribute("value").Should().Be("3");
        cut.Find("input").GetAttribute("aria-invalid").Should().Be("false");
        editContext.GetValidationMessages(IntField).Should().BeEmpty();
    }

    [Fact]
    public void NullSetFromOutside_DiscardsRejectedText()
    {
        var model = new DiscountModel();
        var editContext = new EditContext(model);
        var field = FieldIdentifier.Create(() => model.Discount);
        var cut = Render<MaviInputNumber<decimal?>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Value, model.Discount)
            .Add(x => x.ValueExpression, () => model.Discount)
            .Add(x => x.Max, 100m));
        cut.Find("input").Change("150");
        editContext.GetValidationMessages(field).Should().NotBeEmpty();

        cut.Render(p => p.Add(x => x.Value, null));

        cut.Find("input").GetAttribute("value").Should().BeNullOrEmpty();
        editContext.GetValidationMessages(field).Should().BeEmpty();
    }

    [Fact]
    public async Task ClearError_DiscardsRejectedText()
    {
        // The app may set the value it already had (a "clear" button on an empty field), which is no change to see.
        var editContext = new EditContext(_numbers);
        var cut = RenderIntWithMaxTen(editContext, _ => { });
        cut.Find("input").Change("11");

        await cut.InvokeAsync(() => cut.Instance.ClearError());

        cut.Find("input").GetAttribute("value").Should().Be("0");
        editContext.GetValidationMessages(IntField).Should().BeEmpty();
    }

    [Fact]
    public async Task ClearError_NullableFieldAlreadyNull_ClearsTheError()
    {
        // The bound value is null before and after, so only the rejected text and its error tell the field apart.
        var editContext = new EditContext(_numbers);
        var cut = Render<MaviInputNumber<int?>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Value, _numbers.NullableInt)
            .Add(x => x.ValueExpression, () => _numbers.NullableInt)
            .Add(x => x.Max, 10m));
        var field = FieldIdentifier.Create(() => _numbers.NullableInt);
        cut.Find("input").Change("11");
        editContext.GetValidationMessages(field).Should().NotBeEmpty();
        cut.Find("input").GetAttribute("aria-invalid").Should().Be("true");

        await cut.InvokeAsync(() => cut.Instance.ClearError());

        editContext.GetValidationMessages(field).Should().BeEmpty();
        cut.Find("input").GetAttribute("aria-invalid").Should().Be("false");
        cut.Find("input").GetAttribute("value").Should().BeNullOrEmpty();
        cut.Instance.Value.Should().BeNull();
    }

    [Fact]
    public void ImmediateTyping_OutOfRange_ShowsTypedTextAndKeepsTheValueFromBeforeTheEdit()
    {
        var editContext = new EditContext(_numbers);
        var bound = 0;
        var cut = RenderIntWithMaxTen(editContext, v => bound = v, immediate: true);

        cut.Find("input").Input("1");
        bound.Should().Be(1, "Immediate binds each keystroke that is a valid value");

        cut.Find("input").Input("15");
        cut.Find("input").Change("15");
        cut.Find("input").Blur();

        cut.Find("input").GetAttribute("value").Should().Be("15");
        bound.Should().Be(0, "text that can't be bound leaves the value it had before the edit");
        editContext.GetValidationMessages(IntField).Should().ContainSingle().Which.Should().Contain("must not exceed 10");
    }

    [Fact]
    public async Task Disposal_RemovesTheRejectionMessage()
    {
        var editContext = new EditContext(_numbers);
        var cut = RenderIntWithMaxTen(editContext, _ => { });
        cut.Find("input").Change("11");

        await DisposeComponentsAsync();

        editContext.GetValidationMessages(IntField).Should().BeEmpty();
    }

    [Theory]
    [InlineData("float")]
    [InlineData("double")]
    public void SmallFraction_DisplaysWithoutExponent_AndCommitsAsDisplayed(string kind)
    {
        using var _ = new CultureScope("en-US", "en-US");

        var (shown, focused, messages, edited) = kind switch
        {
            "float" => CommitDisplayedText(() => _smallNumbers.Float, "0.00002"),
            "double" => CommitDisplayedText(() => _smallNumbers.Double, "0.00002"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        shown.Should().Be("0.00001");
        focused.Should().Be("0.00001");
        messages.Should().BeEmpty("the field accepts the text it shows");
        Convert.ToString(edited, CultureInfo.InvariantCulture).Should().Be("2E-05");
    }

    [Fact]
    public void LargeDouble_DisplaysEveryDigitWithoutExponent()
    {
        var cut = Render<MaviInputNumber<double>>(p => p
            .Bind(x => x.Value, 1e20, _ => { })
            .Add(x => x.FormatCulture, CultureInfo.InvariantCulture));

        cut.Find("input").GetAttribute("value").Should().Be("100000000000000000000");
    }

    [Fact]
    public void SmallNegativeFraction_UsesTheFormatCultureWithoutExponent()
    {
        var value = -0.000015;
        var cut = Render<MaviInputNumber<double>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.FormatCulture, new CultureInfo("de-DE")));

        cut.Find("input").GetAttribute("value").Should().Be("-0,000015");

        cut.Find("input").Change("-0,000025");

        value.Should().Be(-0.000025);
    }

    [Fact]
    public void ScientificNotationAllowed_ShowsAndParsesTheExponentForm()
    {
        using var _ = new CultureScope("en-US", "en-US");
        var value = 0.00001;
        var cut = Render<MaviInputNumber<double>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.AllowScientificNotation, true));

        cut.Find("input").GetAttribute("value").Should().Be("1E-05");

        cut.Find("input").Change("2E-05");

        value.Should().Be(0.00002);
    }

    private FieldIdentifier IntField => FieldIdentifier.Create(() => _numbers.Int);

    private IRenderedComponent<MaviInputNumber<int>> RenderIntWithMaxTen(EditContext editContext, Action<int> onChanged, bool immediate = false) =>
        Render<MaviInputNumber<int>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Value, _numbers.Int)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create(this, onChanged))
            .Add(x => x.ValueExpression, () => _numbers.Int)
            .Add(x => x.Max, 10m)
            .Add(x => x.Immediate, immediate));

    private (string? Shown, string? Focused, List<string> Messages, object? Edited) CommitDisplayedText<TValue>(
        Expression<Func<TValue>> field, string edit)
    {
        var editContext = new EditContext(_smallNumbers);
        object? bound = null;
        var cut = Render<MaviInputNumber<TValue>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Value, field.Compile()())
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<TValue>(this, v => bound = v))
            .Add(x => x.ValueExpression, field));

        var shown = cut.Find("input").GetAttribute("value");
        cut.Find("input").Focus();
        var focused = cut.Find("input").GetAttribute("value");

        // Commit the text exactly as the field shows it.
        cut.Find("input").Change(focused);
        var messages = editContext.GetValidationMessages(FieldIdentifier.Create(field)).ToList();

        cut.Find("input").Change(edit);

        return (shown, focused, messages, bound);
    }

    private object? CommitText<TValue>(string text, bool allowScientificNotation = false)
    {
        TValue? bound = default;
        var cut = Render<MaviInputNumber<TValue>>(p => p
            .Bind(x => x.Value, default, v => bound = v)
            .Add(x => x.AllowScientificNotation, allowScientificNotation));

        cut.Find("input").Change(text);

        return bound;
    }

    private FieldIdentifier CommitInForm<TValue>(EditContext editContext, Expression<Func<TValue>> field, string text,
        decimal? min = 1m, decimal? max = 10m)
    {
        var cut = Render<MaviInputNumber<TValue>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Value, field.Compile()())
            .Add(x => x.ValueExpression, field)
            .Add(x => x.Min, min)
            .Add(x => x.Max, max));

        cut.Find("input").Change(text);

        return FieldIdentifier.Create(field);
    }

    private AngleSharp.Dom.IElement RenderField<TValue>(Expression<Func<TValue>> field, decimal? min = null) =>
        Render<MaviInputNumber<TValue>>(p => p
                .Add(x => x.Value, field.Compile()())
                .Add(x => x.ValueExpression, field)
                .Add(x => x.Min, min))
            .Find("input");

    private AngleSharp.Dom.IElement RenderKind(string kind) => kind switch
    {
        "short" => RenderField(() => _numbers.Short),
        "short?" => RenderField(() => _numbers.NullableShort),
        "int" => RenderField(() => _numbers.Int),
        "int?" => RenderField(() => _numbers.NullableInt),
        "long" => RenderField(() => _numbers.Long),
        "long?" => RenderField(() => _numbers.NullableLong),
        "float" => RenderField(() => _numbers.Float),
        "float?" => RenderField(() => _numbers.NullableFloat),
        "double" => RenderField(() => _numbers.Double),
        "double?" => RenderField(() => _numbers.NullableDouble),
        "decimal" => RenderField(() => _numbers.Decimal),
        "decimal?" => RenderField(() => _numbers.NullableDecimal),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private IRenderedComponent<MaviInputNumber<TValue>> RenderMasked<TValue>(TValue value) =>
        Render<MaviInputNumber<TValue>>(p => p
            .Bind(x => x.Value, value, _ => { })
            .Add(x => x.FormatMask, "N0"));

    private sealed class NumbersModel
    {
        public short Short { get; }
        public short? NullableShort { get; }
        public int Int { get; }
        public int? NullableInt { get; }
        public long Long { get; }
        public long? NullableLong { get; }
        public float Float { get; }
        public float? NullableFloat { get; }
        public double Double { get; }
        public double? NullableDouble { get; }
        public decimal Decimal { get; }
        public decimal? NullableDecimal { get; }
    }

    private sealed class DiscountModel
    {
        public decimal? Discount { get; } = 5m;
    }

    private sealed class SmallNumbersModel
    {
        public float Float { get; } = 0.00001f;
        public double Double { get; } = 0.00001;
    }

    private sealed class RangeModel
    {
        [Range(1, 10)]
        public short Short { get; }

        [Range(1, 10)]
        public short? NullableShort { get; }

        [Range(1, 10)]
        [Required]
        [Display(Name = "Quantity")]
        public int Int { get; }

        [Range(1, 10)]
        public int? NullableInt { get; }

        [Range(1, 10)]
        public long Long { get; }

        [Range(1, 10)]
        public long? NullableLong { get; }

        [Range(1, 10)]
        public double Double { get; }
    }
}
