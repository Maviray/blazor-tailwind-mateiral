using System.Linq.Expressions;
using Bunit.Rendering;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The calendar button of the date inputs opens the picker only on a field the user can edit.
///     A read-only field must not offer a way to pick a new date, so its button is disabled and
///     styled like a disabled field's.
/// </summary>
public class DateInputCalendarButtonTests : ComponentTestBase
{
    private const string CALENDAR_BUTTON = "button[aria-label='Open calendar']";

    public DateInputCalendarButtonTests()
    {
        // The inputs import the date picker's JavaScript module after the first render.
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public static TheoryData<Type, string> LockedFields => new()
    {
        { typeof(MaviInputDate<DateTime>), nameof(MaviInputDate<DateTime>.Readonly) },
        { typeof(MaviInputDate<DateTime>), nameof(MaviInputDate<DateTime>.Disabled) },
        { typeof(MaviInputDate<DateTime?>), nameof(MaviInputDate<DateTime?>.Readonly) },
        { typeof(MaviInputDate<DateTime?>), nameof(MaviInputDate<DateTime?>.Disabled) }
    };

    public static TheoryData<Type> DateInputs => [typeof(MaviInputDate<DateTime>), typeof(MaviInputDate<DateTime?>)];

    [Theory]
    [MemberData(nameof(LockedFields))]
    public void LockedField_CalendarButtonIsDisabled(Type inputType, string lockingParameter)
    {
        var cut = RenderDateInput(inputType, lockingParameter);

        var button = cut.Find(CALENDAR_BUTTON);

        button.HasAttribute("disabled").Should().BeTrue();
        button.ClassList.Should().Contain("cursor-not-allowed").And.NotContain("cursor-pointer");
    }

    [Theory]
    [MemberData(nameof(DateInputs))]
    public void ReadonlyField_ClickingTheFieldOrItsButton_LeavesTheCalendarClosed(Type inputType)
    {
        var cut = RenderDateInput(inputType, nameof(MaviInputDate<DateTime>.Readonly));

        cut.Find("input").Click();
        cut.Find(CALENDAR_BUTTON).Click();

        IsCalendarOpen(cut).Should().BeFalse();
    }

    [Theory]
    [MemberData(nameof(DateInputs))]
    public void EditableField_CalendarButtonOpensTheCalendar(Type inputType)
    {
        var cut = RenderDateInput(inputType, lockingParameter: null);

        var button = cut.Find(CALENDAR_BUTTON);
        button.HasAttribute("disabled").Should().BeFalse();
        button.ClassList.Should().Contain("cursor-pointer");

        button.Click();

        IsCalendarOpen(cut).Should().BeTrue();
    }

    private IRenderedComponent<ContainerFragment> RenderDateInput(Type inputType, string? lockingParameter)
    {
        var date = new DateTime(2026, 11, 8);

        return inputType == typeof(MaviInputDate<DateTime?>)
            ? RenderDateInput<DateTime?>(inputType, date, lockingParameter)
            : RenderDateInput(inputType, date, lockingParameter);
    }

    private IRenderedComponent<ContainerFragment> RenderDateInput<TValue>(Type inputType, TValue value, string? lockingParameter) =>
        Render(builder =>
        {
            builder.OpenComponent(0, inputType);
            builder.AddAttribute(1, nameof(MaviInputDate<DateTime>.Value), value);
            builder.AddAttribute(2, nameof(MaviInputDate<DateTime>.ValueExpression), (Expression<Func<TValue>>)(() => value));

            if (lockingParameter != null)
            {
                builder.AddAttribute(3, lockingParameter, true);
            }

            builder.CloseComponent();
        });

    private static bool IsCalendarOpen(IRenderedComponent<ContainerFragment> cut) =>
        cut.FindComponent<MaviDatePicker>().Instance.IsOpen;
}
