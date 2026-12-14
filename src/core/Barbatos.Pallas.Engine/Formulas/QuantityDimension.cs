// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Globalization;
using System.Numerics;
using System.Text;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// The dimension of a quantity: the powers of the seven base quantities of the International System of Units - length
/// L, mass M, time T, electric current I, thermodynamic temperature Θ, amount of substance N and luminous intensity J.
/// </summary>
/// <remarks>
/// <para>
/// A dimension is what a unit says of a quantity once its scale is set aside: a stress in MPa and a pressure in kPa are
/// both L⁻¹·M·T⁻², and a moment in kN·m is L²·M·T⁻². <see cref="FormulaDimensions"/> uses it to tell whether a formula
/// adds a length to an area, which no choice of units makes right (docs/FORMULAS.md §5).
/// </para>
/// <para>
/// An exponent is a fraction, because a root halves it: the dimension of <c>sqrt(A)</c> for an area A is L, and that of
/// <c>H^(3/4)</c> is L^(3/4). It is held as a whole number of 720720ths, 720720 being the least common multiple of 1 to
/// 16, so every fraction of denominator up to 16 is exact and two dimensions compare by their numbers alone - without a
/// type of rational numbers, which .NET does not have and Pallas does not add (docs/ARCHITECTURE.md §12, 17 Sep 2026).
/// </para>
/// </remarks>
public readonly record struct QuantityDimension
{
    // lcm(1, 2, ..., 16): every fraction of denominator up to 16 is a whole number of 720720ths.
    private const long Whole = 720720;

    private readonly long _length;
    private readonly long _mass;
    private readonly long _time;
    private readonly long _current;
    private readonly long _temperature;
    private readonly long _amount;
    private readonly long _intensity;

    private QuantityDimension(long length, long mass, long time, long current, long temperature, long amount, long intensity)
    {
        _length = length;
        _mass = mass;
        _time = time;
        _current = current;
        _temperature = temperature;
        _amount = amount;
        _intensity = intensity;
    }

    /// <summary>Gets the dimension of a pure number, a ratio or an angle: every exponent zero.</summary>
    public static QuantityDimension None => default;

    /// <summary>Gets the dimension of length, L.</summary>
    public static QuantityDimension Length => new(Whole, 0, 0, 0, 0, 0, 0);

    /// <summary>Gets the dimension of mass, M.</summary>
    public static QuantityDimension Mass => new(0, Whole, 0, 0, 0, 0, 0);

    /// <summary>Gets the dimension of time, T.</summary>
    public static QuantityDimension Time => new(0, 0, Whole, 0, 0, 0, 0);

    /// <summary>Gets the dimension of electric current, I.</summary>
    public static QuantityDimension ElectricCurrent => new(0, 0, 0, Whole, 0, 0, 0);

    /// <summary>Gets the dimension of thermodynamic temperature, Θ.</summary>
    public static QuantityDimension Temperature => new(0, 0, 0, 0, Whole, 0, 0);

    /// <summary>Gets the dimension of amount of substance, N.</summary>
    public static QuantityDimension AmountOfSubstance => new(0, 0, 0, 0, 0, Whole, 0);

    /// <summary>Gets the dimension of luminous intensity, J.</summary>
    public static QuantityDimension LuminousIntensity => new(0, 0, 0, 0, 0, 0, Whole);

    /// <summary>Gets a value indicating whether this is the dimension of a pure number.</summary>
    public bool IsNone => this == default;

    /// <summary>The dimension of a product: the exponents added.</summary>
    /// <param name="left">The dimension of the first factor.</param>
    /// <param name="right">The dimension of the second factor.</param>
    /// <returns>The dimension of the product.</returns>
    /// <exception cref="OverflowException">An exponent leaves the range a dimension holds.</exception>
    public static QuantityDimension operator *(QuantityDimension left, QuantityDimension right) => left.Multiply(right);

    /// <summary>The dimension of a quotient: the exponents of the divisor subtracted.</summary>
    /// <param name="left">The dimension of the dividend.</param>
    /// <param name="right">The dimension of the divisor.</param>
    /// <returns>The dimension of the quotient.</returns>
    /// <exception cref="OverflowException">An exponent leaves the range a dimension holds.</exception>
    public static QuantityDimension operator /(QuantityDimension left, QuantityDimension right) => left.Divide(right);

    /// <summary>The dimension of this quantity multiplied by another: the exponents added.</summary>
    /// <param name="other">The dimension of the other factor.</param>
    /// <returns>The dimension of the product.</returns>
    /// <exception cref="OverflowException">An exponent leaves the range a dimension holds.</exception>
    public QuantityDimension Multiply(QuantityDimension other) => Product(other) ?? throw Overflow();

    /// <summary>The dimension of this quantity divided by another: the exponents of the divisor subtracted.</summary>
    /// <param name="other">The dimension of the divisor.</param>
    /// <returns>The dimension of the quotient.</returns>
    /// <exception cref="OverflowException">An exponent leaves the range a dimension holds.</exception>
    public QuantityDimension Divide(QuantityDimension other) => Quotient(other) ?? throw Overflow();

    /// <summary>The dimension of a whole power of this quantity: every exponent multiplied.</summary>
    /// <param name="exponent">The power: <c>Length.Pow(4)</c> is the dimension of mm⁴.</param>
    /// <returns>The dimension of the power.</returns>
    /// <exception cref="OverflowException">An exponent leaves the range a dimension holds.</exception>
    public QuantityDimension Pow(int exponent) => Power(exponent, 1) ?? throw Overflow();

    /// <summary>
    /// Writes the dimension as ISO 80000-1 does, the base quantities in their order with their exponents:
    /// <c>L²·M·T⁻²</c> for a moment, <c>L^(3/4)</c> for a power of three quarters, <c>1</c> for a pure number.
    /// </summary>
    /// <returns>The dimension's text.</returns>
    public override string ToString()
    {
        StringBuilder text = new();
        Append(text, "L", _length);
        Append(text, "M", _mass);
        Append(text, "T", _time);
        Append(text, "I", _current);
        Append(text, "Θ", _temperature);
        Append(text, "N", _amount);
        Append(text, "J", _intensity);
        return text.Length == 0 ? "1" : text.ToString();
    }

    /// <summary>The dimension of a product, or <see langword="null"/> when an exponent would leave the range a dimension holds.</summary>
    internal QuantityDimension? Product(QuantityDimension other) => Combine(other, static (exponent, factor) => Exponent((Int128)exponent + factor));

    /// <summary>The dimension of a quotient, or <see langword="null"/> when an exponent would leave the range a dimension holds.</summary>
    internal QuantityDimension? Quotient(QuantityDimension other) => Combine(other, static (exponent, divisor) => Exponent((Int128)exponent - divisor));

    /// <summary>
    /// The dimension of this quantity raised to a fraction of positive denominator - <c>sqrt</c> is the power 1/2,
    /// <c>H^(3/4)</c> the power 3/4 - or <see langword="null"/> when an exponent would not be a whole number of 720720ths
    /// or would leave the range a dimension holds.
    /// </summary>
    internal QuantityDimension? Power(long numerator, long denominator) =>
        Combine(None, (exponent, _) => Scaled(exponent, numerator, denominator));

    private static OverflowException Overflow() => new("An exponent leaves the range a dimension holds.");

    private static long? Exponent(Int128 exact) => exact < long.MinValue || exact > long.MaxValue ? null : (long)exact;

    // The product is exact in 128 bits; it must divide by the denominator and come back within a long.
    private static long? Scaled(long exponent, long numerator, long denominator)
    {
        Int128 product = (Int128)exponent * numerator;
        return product % denominator == 0 ? Exponent(product / denominator) : null;
    }

    // Each exponent of the result from the exponents of the two operands, or null if one of them has none. The seven are
    // read out one by one rather than in one condition, so that mutation testing can change any of them (CLAUDE.md).
    private QuantityDimension? Combine(QuantityDimension other, Func<long, long, long?> exponent)
    {
        long? length = exponent(_length, other._length);
        long? mass = exponent(_mass, other._mass);
        long? time = exponent(_time, other._time);
        long? current = exponent(_current, other._current);
        long? temperature = exponent(_temperature, other._temperature);
        long? amount = exponent(_amount, other._amount);
        long? intensity = exponent(_intensity, other._intensity);
        if (length is null || mass is null || time is null || current is null || temperature is null || amount is null || intensity is null)
        {
            return null;
        }

        return new QuantityDimension(length.Value, mass.Value, time.Value, current.Value, temperature.Value, amount.Value, intensity.Value);
    }

    private static void Append(StringBuilder text, string symbol, long exponent)
    {
        if (exponent == 0)
        {
            return;
        }

        if (text.Length > 0)
        {
            text.Append('·');
        }

        text.Append(symbol);
        long divisor = (long)BigInteger.GreatestCommonDivisor(exponent, Whole);
        long numerator = exponent / divisor;
        long denominator = Whole / divisor;
        if (denominator != 1)
        {
            text.Append(CultureInfo.InvariantCulture, $"^({numerator}/{denominator})");
        }
        else if (numerator != 1)
        {
            text.Append(Superscript(numerator));
        }
    }

    private static string Superscript(long exponent)
    {
        StringBuilder text = new();
        foreach (char digit in exponent.ToString(CultureInfo.InvariantCulture))
        {
            text.Append(SuperscriptOf(digit));
        }

        return text.ToString();
    }

    private static char SuperscriptOf(char digit) => digit switch
    {
        '-' => '⁻',
        '0' => '⁰',
        '1' => '¹',
        '2' => '²',
        '3' => '³',
        '4' => '⁴',
        '5' => '⁵',
        '6' => '⁶',
        '7' => '⁷',
        '8' => '⁸',
        _ => '⁹',
    };
}
