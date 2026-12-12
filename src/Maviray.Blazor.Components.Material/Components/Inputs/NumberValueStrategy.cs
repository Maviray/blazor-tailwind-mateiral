using System.Globalization;
using System.Numerics;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     <see cref="NumericValueStrategy{TValue}" /> for the number type <typeparamref name="TNumber" />, bound
///     as itself or as its nullable form. Written once with generic math; the two delegates move a value
///     between <typeparamref name="TNumber" /> and <typeparamref name="TValue" /> without boxing.
/// </summary>
/// <typeparam name="TNumber">short, int, long, float, double or decimal.</typeparam>
/// <typeparam name="TValue"><typeparamref name="TNumber" /> or its nullable form.</typeparam>
internal sealed class NumberValueStrategy<TNumber, TValue> : NumericValueStrategy<TValue>
    where TNumber : struct, INumber<TNumber>
{
    private readonly Func<TNumber, int, TNumber>? _round;
    private readonly Func<TValue?, TNumber?> _unwrap;
    private readonly Func<TNumber, TValue> _wrap;

    /// <param name="isInteger">Whether <typeparamref name="TNumber" /> holds whole numbers only.</param>
    /// <param name="wrap">Turns a number into a bound value.</param>
    /// <param name="unwrap">Turns a bound value into a number, or null.</param>
    /// <param name="round">Rounds a fractional number, midpoints away from zero; null for integers.</param>
    public NumberValueStrategy(bool isInteger, Func<TNumber, TValue> wrap, Func<TValue?, TNumber?> unwrap, Func<TNumber, int, TNumber>? round)
    {
        IsInteger = isInteger;
        _wrap = wrap;
        _unwrap = unwrap;
        _round = round;
    }

    public override bool IsInteger { get; }

    public override bool TryParse(string text, NumberStyles styles, IFormatProvider provider, out TValue value)
    {
        if (TNumber.TryParse(text, styles, provider, out var number))
        {
            value = _wrap(number);
            return true;
        }

        value = default!;
        return false;
    }

    public override string? Format(TValue? value, string? format, IFormatProvider provider) =>
        _unwrap(value) is not { } number
            ? null
            : FormatSpecialValue(number) ?? number.ToString(format, provider);

    public override string? FormatWithoutExponent(TValue? value, NumberFormatInfo format) =>
        _unwrap(value) is not { } number
            ? null
            : FormatSpecialValue(number)
              // The default invariant text is the shortest that reads back to the same value.
              ?? NumericValueConverter.WithoutExponent(number.ToString(null, CultureInfo.InvariantCulture), format);

    private static string? FormatSpecialValue(TNumber number) =>
        TNumber.IsNaN(number)
            ? "NaN"
            : TNumber.IsInfinity(number)
                ? TNumber.IsNegative(number) ? "-∞" : "∞"
                : null;

    public override bool IsNaN(TValue? value) => _unwrap(value) is { } number && TNumber.IsNaN(number);

    public override bool IsFinite(TValue? value) => _unwrap(value) is not { } number || TNumber.IsFinite(number);

    public override TValue Round(TValue value, int decimals) =>
        _round is not null && _unwrap(value) is { } number ? _wrap(_round(number, decimals)) : value;

    public override int CompareTo(TValue? value, decimal bound) =>
        _unwrap(value) is { } number ? decimal.CreateSaturating(number).CompareTo(bound) : 0;
}
