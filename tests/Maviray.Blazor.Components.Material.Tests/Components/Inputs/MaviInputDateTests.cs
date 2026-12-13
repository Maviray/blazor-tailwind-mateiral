using System.Globalization;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     <see cref="MaviInputDate{TValue}" /> binds <c>DateTime</c> and <c>DateTime?</c>, parses and shows dates in
///     one culture, and keeps text it could not parse on screen with its error.
/// </summary>
public class MaviInputDateTests : ComponentTestBase
{
    private static readonly CultureInfo BritishEnglish = new("en-GB");

    public MaviInputDateTests()
    {
        // The input imports the date picker's JavaScript module after the first render.
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void InputDate_BindsDateTimeAndNullable()
    {
        var date = new DateTime(2026, 3, 9);
        DateTime? nullableDate = null;
        var dateField = Render<MaviInputDate<DateTime>>(p => p
            .Bind(x => x.Value, date, v => date = v)
            .Add(x => x.FormatCulture, BritishEnglish));
        var nullableField = Render<MaviInputDate<DateTime?>>(p => p
            .Bind(x => x.Value, nullableDate, v => nullableDate = v)
            .Add(x => x.FormatCulture, BritishEnglish));

        dateField.Find("input").Change("11/12/2026");
        nullableField.Find("input").Change("11/12/2026");

        date.Should().Be(new DateTime(2026, 12, 11));
        nullableDate.Should().Be(new DateTime(2026, 12, 11));

        nullableField.Find("input").Change(string.Empty);

        nullableDate.Should().BeNull();
    }

    [Fact]
    public void InputDate_UnsupportedType_Throws()
    {
        var rendering = () => Render<MaviInputDate<string>>(p => p.Bind(x => x.Value, "2026-03-09", _ => { }));

        rendering.Should().Throw<InvalidOperationException>()
            .WithMessage("*MaviInputDate does not support System.String*");
    }

    [Fact]
    public void TypedDateField_ShowsFormatHint()
    {
        using var _ = new CultureScope("de-DE", "en-US");
        var value = new DateTime(2026, 3, 9);

        var cut = Render<MaviInputDate<DateTime>>(p => p.Bind(x => x.Value, value, v => value = v));

        cut.Find("[id$='-helper']").TextContent.Trim().Should().Be("Format: dd.MM.yyyy");
        cut.Find("input").GetAttribute("aria-describedby").Should().EndWith("-helper");
    }

    [Fact]
    public void FormatHint_YieldsToHelperText_AndHidesOnLockedFields()
    {
        var value = new DateTime(2026, 3, 9);

        var withHelper = Render<MaviInputDate<DateTime>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.HelperText, "Pick the day"));
        var locked = Render<MaviInputDate<DateTime>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Readonly, true));

        withHelper.Find("[id$='-helper']").TextContent.Trim().Should().Be("Pick the day");
        locked.FindAll("[id$='-helper']").Should().BeEmpty();
    }

    [Fact]
    public void DateField_ParsesAndDisplaysInOneCulture()
    {
        using var _ = new CultureScope("en-US", "en-US");
        var value = new DateTime(2026, 3, 9);
        var cut = Render<MaviInputDate<DateTime>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.FormatCulture, BritishEnglish));

        cut.Find("input").Change("11/12/2026");

        value.Should().Be(new DateTime(2026, 12, 11));
        cut.Find("input").GetAttribute("value").Should().Be("11/12/2026");
    }

    [Fact]
    public void RejectedText_StaysVisibleWithItsError_UntilAValidCommit()
    {
        var model = new DateModel { Start = new DateTime(2026, 3, 9) };
        var editContext = new EditContext(model);
        var field = FieldIdentifier.Create(() => model.Start);
        var cut = Render<MaviInputDate<DateTime>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Value, model.Start)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime>(this, v => model.Start = v))
            .Add(x => x.ValueExpression, () => model.Start)
            .Add(x => x.Label, "Start")
            .Add(x => x.FormatCulture, BritishEnglish));

        cut.Find("input").Change("not a date");
        cut.Find("input").Blur();

        model.Start.Should().Be(new DateTime(2026, 3, 9));
        cut.Find("input").GetAttribute("value").Should().Be("not a date");
        editContext.GetValidationMessages(field).Should().ContainSingle().Which.Should().Contain("Start");

        cut.Find("input").Change("01/02/2026");

        cut.Find("input").GetAttribute("value").Should().Be("01/02/2026");
        editContext.GetValidationMessages(field).Should().BeEmpty();
    }

    // The calendar highlights the date the field held, so picking it again is the natural way to drop rejected text;
    // the value doesn't change then, and only the validation-state notification reaches a ValidationMessage.
    [Theory]
    [InlineData("Sunday, 31 January 2027", "31/01/2027")]
    [InlineData("Saturday, 30 January 2027", "30/01/2027")]
    public void RejectedText_ClearedByPickingADate_ClearsTheValidationMessage(string day, string shown)
    {
        var model = new DateModel { Start = new DateTime(2027, 1, 31) };
        var editContext = new EditContext(model);
        var cut = Render<MaviInputDate<DateTime>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Value, model.Start)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime>(this, v => model.Start = v))
            .Add(x => x.ValueExpression, () => model.Start)
            .Add(x => x.Label, "Start")
            .Add(x => x.FormatCulture, BritishEnglish));
        var message = Render<ValidationMessage<DateTime>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.For, () => model.Start));

        cut.Find("input").Change("31/02/2027");
        cut.Find("input").Blur();
        message.FindAll(".validation-message").Should().ContainSingle();

        cut.Find("button[aria-label='Choose date']").Click();
        cut.Find($"[role=dialog] [role=gridcell] button[aria-label='{day}']").Click();

        cut.Find("input").GetAttribute("value").Should().Be(shown);
        editContext.GetValidationMessages().Should().BeEmpty();
        message.FindAll(".validation-message").Should().BeEmpty();
    }

    [Fact]
    public void RejectedText_GoesWhenValueChangesFromOutside()
    {
        DateTime? value = new DateTime(2026, 3, 9);
        var cut = Render<MaviInputDate<DateTime?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.ValueExpression, () => value)
            .Add(x => x.FormatCulture, BritishEnglish));

        cut.Find("input").Change("garbage");
        cut.Render(p => p.Add(x => x.Value, new DateTime(2027, 1, 2)));

        cut.Find("input").GetAttribute("value").Should().Be("02/01/2027");
    }

    [Fact]
    public void NullableField_ClearButton_EmptiesTheValue_AndNonNullableHasNone()
    {
        DateTime? nullable = new DateTime(2026, 3, 9);
        var plain = new DateTime(2026, 3, 9);
        var nullableField = Render<MaviInputDate<DateTime?>>(p => p.Bind(x => x.Value, nullable, v => nullable = v));
        var plainField = Render<MaviInputDate<DateTime>>(p => p.Bind(x => x.Value, plain, v => plain = v));

        plainField.FindAll("button[aria-label='Clear date']").Should().BeEmpty();
        nullableField.Find("button[aria-label='Clear date']").Click();

        nullable.Should().BeNull();
    }

    private sealed class DateModel
    {
        public DateTime Start { get; set; }
    }
}
