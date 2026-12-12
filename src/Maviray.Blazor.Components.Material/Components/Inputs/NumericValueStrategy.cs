using System.Globalization;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     The number operations <see cref="MaviInputNumber{TValue}" /> needs, for one supported value type.
///     <see cref="NumericValueConverter.For{TValue}" /> picks the implementation once per value type, so the
///     component never checks types while the user types.
/// </summary>
/// <typeparam name="TValue">A supported number type, or its nullable form.</typeparam>
internal abstract class NumericValueStrategy<TValue>
{
    /// <summary>Whether the type holds whole numbers only: short, int, long and their nullables.</summary>
    public abstract bool IsInteger { get; }

    /// <summary>Parses text that is not empty. Leading and trailing white space is allowed.</summary>
    public abstract bool TryParse(string text, NumberStyles styles, IFormatProvider provider, out TValue value);

    /// <summary>
    ///     Formats a value with an optional .NET format string; <see langword="null" /> for a null value.
    ///     NaN and the infinities read "NaN", "∞" and "-∞".
    /// </summary>
    /// <exception cref="FormatException">The format string is not valid for the type.</exception>
    public abstract string? Format(TValue? value, string? format, IFormatProvider provider);

    /// <summary>
    ///     Formats a value with every digit needed to read it back and no exponent (0.00001, never 1E-05),
    ///     in the given number format; <see langword="null" /> for a null value. NaN and the infinities read
    ///     as in <see cref="Format" />.
    /// </summary>
    public abstract string? FormatWithoutExponent(TValue? value, NumberFormatInfo format);

    /// <summary>Whether the value is NaN. Always false for integers and null.</summary>
    public abstract bool IsNaN(TValue? value);

    /// <summary>Whether the value is neither NaN nor infinite. Always true for integers and null.</summary>
    public abstract bool IsFinite(TValue? value);

    /// <summary>Rounds to the given number of decimals, midpoints away from zero. Integers and null are returned unchanged.</summary>
    public abstract TValue Round(TValue value, int decimals);

    /// <summary>
    ///     Compares the value with a bound: negative when below it, zero when equal, positive when above.
    ///     Values beyond the decimal range compare as decimal's minimum or maximum. Null compares as equal.
    /// </summary>
    public abstract int CompareTo(TValue? value, decimal bound);
}
