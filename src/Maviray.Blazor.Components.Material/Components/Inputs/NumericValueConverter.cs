using System.Globalization;
using System.Numerics;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     Parsing and formatting for <see cref="MaviInputNumber{TValue}" />, without reflection.
///     <see cref="For{TValue}" /> compares <c>typeof(TValue)</c> with the supported types once and returns a
///     <see cref="NumericValueStrategy{TValue}" /> written with generic math; the rest is type-independent.
/// </summary>
internal static class NumericValueConverter
{
    // Doubles at or beyond this magnitude don't fit in a decimal.
    private const double DECIMAL_MAGNITUDE_LIMIT = 7.9e28;

    /// <summary>
    ///     The strategy for <typeparamref name="TValue" />: short, int, long, float, double, decimal or one of
    ///     their nullables. <see langword="null" /> for any other type.
    /// </summary>
    public static NumericValueStrategy<TValue>? For<TValue>()
    {
        var type = typeof(TValue);
        object? strategy = null;

        if (type == typeof(short))
        {
            strategy = Integer<short>();
        }
        else if (type == typeof(short?))
        {
            strategy = NullableInteger<short>();
        }
        else if (type == typeof(int))
        {
            strategy = Integer<int>();
        }
        else if (type == typeof(int?))
        {
            strategy = NullableInteger<int>();
        }
        else if (type == typeof(long))
        {
            strategy = Integer<long>();
        }
        else if (type == typeof(long?))
        {
            strategy = NullableInteger<long>();
        }
        else if (type == typeof(float))
        {
            strategy = Fractional<float>(RoundSingle);
        }
        else if (type == typeof(float?))
        {
            strategy = NullableFractional<float>(RoundSingle);
        }
        else if (type == typeof(double))
        {
            strategy = Fractional<double>(RoundDouble);
        }
        else if (type == typeof(double?))
        {
            strategy = NullableFractional<double>(RoundDouble);
        }
        else if (type == typeof(decimal))
        {
            strategy = Fractional<decimal>(RoundDecimal);
        }
        else if (type == typeof(decimal?))
        {
            strategy = NullableFractional<decimal>(RoundDecimal);
        }

        return strategy as NumericValueStrategy<TValue>;
    }

    /// <summary>
    ///     The number styles to parse with: signed whole numbers for the integer types; a decimal point and
    ///     group separators for the fractional types, plus an exponent when <paramref name="allowExponent" />.
    /// </summary>
    public static NumberStyles StylesFor(bool isInteger, bool allowExponent) =>
        isInteger
            ? NumberStyles.Integer
            : allowExponent
                ? NumberStyles.Number | NumberStyles.AllowExponent
                : NumberStyles.Number;

    /// <summary>
    ///     Removes what a formatted value adds around the digits: the currency and percent symbols and, unless
    ///     <paramref name="keepGroupSeparators" />, the group separators. The result is trimmed.
    /// </summary>
    public static string Clean(string text, NumberFormatInfo format, bool keepGroupSeparators)
    {
        var cleaned = Remove(text.Trim(), format.CurrencySymbol);
        cleaned = Remove(cleaned, format.PercentSymbol);

        if (!keepGroupSeparators)
        {
            cleaned = Remove(cleaned, format.NumberGroupSeparator);
            cleaned = Remove(cleaned, format.CurrencyGroupSeparator);
        }

        return cleaned.Trim();
    }

    /// <summary>
    ///     A <see cref="System.ComponentModel.DataAnnotations.RangeAttribute" /> limit as a decimal. Limits
    ///     given as text are parsed in the culture the attribute names. Returns <see langword="null" /> for a
    ///     limit a decimal can't hold, such as <see cref="double.MaxValue" />, which then means "no limit".
    /// </summary>
    public static decimal? ToRangeLimit(object? limit, bool parseInInvariantCulture) => limit switch
    {
        int whole => whole,
        double fraction when double.IsFinite(fraction) && Math.Abs(fraction) < DECIMAL_MAGNITUDE_LIMIT => (decimal)fraction,
        string text when decimal.TryParse(text, NumberStyles.Number | NumberStyles.AllowExponent,
            parseInInvariantCulture ? CultureInfo.InvariantCulture : CultureInfo.CurrentCulture, out var parsed) => parsed,
        _ => null
    };

    /// <summary>
    ///     Writes an invariant number such as "-1.25E-05" without its exponent ("-0.0000125"), keeping every
    ///     digit, then switches to the culture's decimal separator and negative sign. Text without an
    ///     exponent only gets the culture's symbols.
    /// </summary>
    public static string WithoutExponent(string invariantNumber, NumberFormatInfo format)
    {
        var negative = invariantNumber.StartsWith('-');
        var unsigned = negative ? invariantNumber[1..] : invariantNumber;
        var exponentAt = unsigned.IndexOfAny(['E', 'e']);

        string digitsWithPoint;

        if (exponentAt < 0)
        {
            digitsWithPoint = unsigned;
        }
        else
        {
            var mantissa = unsigned[..exponentAt];
            var exponent = int.Parse(unsigned[(exponentAt + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            var pointAt = mantissa.IndexOf('.', StringComparison.Ordinal);
            var digits = pointAt < 0 ? mantissa : mantissa.Remove(pointAt, 1);

            // Where the decimal point lands once the exponent is applied, counted in digits from the left.
            var integerDigits = (pointAt < 0 ? mantissa.Length : pointAt) + exponent;

            digitsWithPoint = integerDigits <= 0
                ? "0." + new string('0', -integerDigits) + digits
                : integerDigits >= digits.Length
                    ? digits + new string('0', integerDigits - digits.Length)
                    : digits[..integerDigits] + "." + digits[integerDigits..];
        }

        var localized = digitsWithPoint.Replace(".", format.NumberDecimalSeparator, StringComparison.Ordinal);

        return negative ? format.NegativeSign + localized : localized;
    }

    private static string Remove(string text, string token) =>
        string.IsNullOrEmpty(token) ? text : text.Replace(token, string.Empty, StringComparison.Ordinal);

    private static NumberValueStrategy<T, T> Integer<T>() where T : struct, INumber<T> =>
        new(isInteger: true, static number => number, static value => value, round: null);

    private static NumberValueStrategy<T, T?> NullableInteger<T>() where T : struct, INumber<T> =>
        new(isInteger: true, static number => number, static value => value, round: null);

    private static NumberValueStrategy<T, T> Fractional<T>(Func<T, int, T> round) where T : struct, INumber<T> =>
        new(isInteger: false, static number => number, static value => value, round);

    private static NumberValueStrategy<T, T?> NullableFractional<T>(Func<T, int, T> round) where T : struct, INumber<T> =>
        new(isInteger: false, static number => number, static value => value, round);

    // Math.Round takes 0-15 digits for doubles and 0-28 for decimals.
    private static float RoundSingle(float value, int decimals) =>
        (float)Math.Round(value, Math.Clamp(decimals, 0, 15), MidpointRounding.AwayFromZero);

    private static double RoundDouble(double value, int decimals) =>
        Math.Round(value, Math.Clamp(decimals, 0, 15), MidpointRounding.AwayFromZero);

    private static decimal RoundDecimal(decimal value, int decimals) =>
        Math.Round(value, Math.Clamp(decimals, 0, 28), MidpointRounding.AwayFromZero);
}
