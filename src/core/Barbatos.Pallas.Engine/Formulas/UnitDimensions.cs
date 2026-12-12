// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Immutable;
using System.Globalization;
using System.Text;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// Reads the dimension of a unit written as standards and calculation sheets write it: <c>kN·m/m</c>, <c>mm²</c>,
/// <c>kN/m³</c>, <c>J/(kg·K)</c>, <c>s·m^(-3/4)</c>.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="SI"/> reads the units of the International System with their prefixes from quecto to quetta, the units
/// accepted for use with it (min, h, d, °, ′, ″, ha, L, t, Da, eV), and bar, % and ‰. A unit is a product of symbols
/// joined by <c>·</c>, <c>⋅</c>, <c>*</c>, <c>.</c> or a space, each with a power written in superscript (<c>m²</c>,
/// <c>s⁻¹</c>) or after a caret (<c>m^2</c>, <c>m^-1</c>, <c>m^(3/4)</c>), then at most one solidus and one symbol or a
/// product in parentheses: <c>W/(m·K)</c>, as ISO 80000-1 writes it, and never <c>W/m/K</c> or <c>W/m·K</c>, which could
/// mean two things. <c>1</c> and <c>-</c> are the unit of a pure number, and <c>1/s</c> is a reciprocal.
/// </para>
/// <para>
/// An application adds the symbols of its own practice with <see cref="With(string, QuantityDimension)"/>: <c>T</c> for
/// the tonne-force of older Vietnamese and Russian documents, where the SI reads the tesla, or <c>g</c> for an
/// acceleration counted in multiples of g_n, where the SI reads the gram. A symbol it adds is read whole, before those of
/// the SI, and takes no prefix; a prefix is read only before a symbol of the SI, so <c>kg</c> remains the kilogram when
/// <c>g</c> has been given another meaning.
/// </para>
/// <para>
/// Only the dimension is read, never the scale: kN and N, mm and m have one dimension, because a formula of a design code
/// writes its conversions as numbers, <c>/ 1e6</c>, that no check of units can tell from a coefficient. Text is compared
/// after Unicode normalization form C, so the ohm sign reads as the Greek capital omega that the SI writes.
/// </para>
/// </remarks>
public sealed class UnitDimensions
{
    private readonly ImmutableDictionary<string, QuantityDimension> _symbols;

    private UnitDimensions(ImmutableDictionary<string, QuantityDimension> symbols) => _symbols = symbols;

    /// <summary>Gets the units of the International System with their prefixes, the units accepted for use with it, bar, % and ‰.</summary>
    public static UnitDimensions SI { get; } = new(ImmutableDictionary<string, QuantityDimension>.Empty);

    /// <summary>Gives a symbol a dimension of the application's own, read whole and before the symbols of the SI.</summary>
    /// <param name="symbol">The symbol, such as <c>T</c> for the tonne-force: no digit, space, separator, solidus, caret, parenthesis or superscript.</param>
    /// <param name="dimension">Its dimension.</param>
    /// <returns>New units with the symbol added or given its new dimension; these units are left as they are.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="symbol"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="symbol"/> is empty or <c>-</c>, or holds a character a symbol cannot hold.</exception>
    public UnitDimensions With(string symbol, QuantityDimension dimension)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        string text = Normalized(symbol);
        if (text.Length == 0 || text == "-" || !text.All(IsSymbolCharacter))
        {
            throw new ArgumentException($"\"{symbol}\" cannot be the symbol of a unit.", nameof(symbol));
        }

        return new UnitDimensions(_symbols.SetItem(text, dimension));
    }

    /// <summary>Gives a symbol the dimension of a unit these units read: <c>With("T", "kN")</c>.</summary>
    /// <param name="symbol">The symbol: no digit, space, separator, solidus, caret, parenthesis or superscript.</param>
    /// <param name="unit">A unit of the dimension to give it.</param>
    /// <returns>New units with the symbol added or given its new dimension; these units are left as they are.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="symbol"/> or <paramref name="unit"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="symbol"/> cannot be a symbol, as for <see cref="With(string, QuantityDimension)"/>, or these units do not
    /// read <paramref name="unit"/>.
    /// </exception>
    public UnitDimensions With(string symbol, string unit)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        ArgumentNullException.ThrowIfNull(unit);
        if (!TryParse(unit, out QuantityDimension dimension))
        {
            throw new ArgumentException($"\"{unit}\" is not a unit these units read.", nameof(unit));
        }

        return With(symbol, dimension);
    }

    /// <summary>Reads the dimension of a unit.</summary>
    /// <param name="unit">The unit: <c>kN·m/m</c>, <c>mm⁴</c>, <c>-</c>.</param>
    /// <param name="dimension">Its dimension, when the method returns <see langword="true"/>; otherwise <see cref="QuantityDimension.None"/>.</param>
    /// <returns><see langword="true"/> if the unit is written as these units read it and every symbol in it is known.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="unit"/> is <see langword="null"/>.</exception>
    public bool TryParse(string unit, out QuantityDimension dimension)
    {
        ArgumentNullException.ThrowIfNull(unit);
        QuantityDimension? read = Read(Normalized(unit).Trim());
        dimension = read ?? QuantityDimension.None;
        return read is not null;
    }

    private static string Normalized(string text) => text.IsNormalized(NormalizationForm.FormC) ? text : text.Normalize(NormalizationForm.FormC);

    private static bool IsSeparator(char character) => character is '·' or '⋅' or '*' or '.';

    private static bool IsSymbolCharacter(char character) =>
        !char.IsWhiteSpace(character)
        && !char.IsAsciiDigit(character)
        && !IsSeparator(character)
        && character is not ('/' or '^' or '(' or ')' or '⁻')
        && SuperscriptDigit(character) < 0;

    private static int SuperscriptDigit(char character) => character switch
    {
        '⁰' => 0,
        '¹' => 1,
        '²' => 2,
        '³' => 3,
        '⁴' => 4,
        '⁵' => 5,
        '⁶' => 6,
        '⁷' => 7,
        '⁸' => 8,
        '⁹' => 9,
        _ => -1,
    };

    private static bool IsAt(string text, int position, char character) => position < text.Length && text[position] == character;

    private static void SkipSpaces(string text, ref int position)
    {
        while (position < text.Length && char.IsWhiteSpace(text[position]))
        {
            position++;
        }
    }

    // A whole number with its sign: 2, -1, +3, −1.
    private static long? Integer(string text, ref int position)
    {
        bool negative = IsAt(text, position, '-') || IsAt(text, position, '−');
        if (negative || IsAt(text, position, '+'))
        {
            position++;
        }

        int start = position;
        while (position < text.Length && char.IsAsciiDigit(text[position]))
        {
            position++;
        }

        bool read = long.TryParse(text.AsSpan(start, position - start), NumberStyles.None, CultureInfo.InvariantCulture, out long value);
        return read ? (negative ? -value : value) : null;
    }

    // A whole number in superscript, with its sign: ², ⁻¹.
    private static long? Superscript(string text, ref int position)
    {
        bool negative = IsAt(text, position, '⁻');
        if (negative)
        {
            position++;
        }

        StringBuilder digits = new();
        while (position < text.Length && SuperscriptDigit(text[position]) >= 0)
        {
            digits.Append((char)('0' + SuperscriptDigit(text[position])));
            position++;
        }

        bool read = long.TryParse(digits.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out long value);
        return read ? (negative ? -value : value) : null;
    }

    private static bool IsPrefix(string text) => text is "q" or "r" or "y" or "z" or "a" or "f" or "p" or "n" or "µ" or "μ"
        or "m" or "c" or "d" or "da" or "h" or "k" or "M" or "G" or "T" or "P" or "E" or "Z" or "Y" or "R" or "Q";

    // The degree Celsius, and the units accepted for use with the SI that take no prefix.
    private static bool TakesPrefix(string symbol) => symbol is not ("°C" or "min" or "h" or "d" or "°" or "′" or "″" or "ha" or "%" or "‰");

    // The SI Brochure (9th edition, 2019), tables 2, 4 and 8, with bar, % and ‰.
    private static QuantityDimension? Standard(string symbol)
    {
        QuantityDimension length = QuantityDimension.Length;
        QuantityDimension time = QuantityDimension.Time;
        QuantityDimension current = QuantityDimension.ElectricCurrent;
        QuantityDimension energy = QuantityDimension.Mass * length * length / (time * time);
        return symbol switch
        {
            "m" => length,
            "g" or "t" or "Da" => QuantityDimension.Mass,
            "s" or "min" or "h" or "d" => time,
            "A" => current,
            "K" or "°C" => QuantityDimension.Temperature,
            "mol" => QuantityDimension.AmountOfSubstance,
            "cd" or "lm" => QuantityDimension.LuminousIntensity,
            "rad" or "sr" or "°" or "′" or "″" or "%" or "‰" => QuantityDimension.None,
            "Hz" or "Bq" => QuantityDimension.None / time,
            "N" => energy / length,
            "Pa" or "bar" => energy / (length * length * length),
            "J" or "eV" => energy,
            "W" => energy / time,
            "C" => time * current,
            "V" => energy / (time * current),
            "F" => time * time * current * current / energy,
            "Ω" => energy / (time * current * current),
            "S" => time * current * current / energy,
            "Wb" => energy / current,
            "T" => energy / (current * length * length),
            "H" => energy / (current * current),
            "lx" => QuantityDimension.LuminousIntensity / (length * length),
            "Gy" or "Sv" => energy / QuantityDimension.Mass,
            "kat" => QuantityDimension.AmountOfSubstance / time,
            "ha" => length * length,
            "L" or "l" => length * length * length,
            _ => null,
        };
    }

    // unit := "1" | "-" | ("1" | product) ["/" ("(" product ")" | factor)]
    private QuantityDimension? Read(string text)
    {
        if (text is "1" or "-")
        {
            return QuantityDimension.None;
        }

        // A symbol never starts with a digit, so a leading 1 is the numerator of a reciprocal: 1/s.
        int position = 0;
        QuantityDimension? above = QuantityDimension.None;
        if (text.StartsWith('1'))
        {
            position = 1;
        }
        else
        {
            above = Product(text, ref position);
        }

        SkipSpaces(text, ref position);
        if (above is null || position == text.Length)
        {
            return above;
        }

        if (text[position] != '/')
        {
            return null;
        }

        position++;
        SkipSpaces(text, ref position);
        QuantityDimension? below = IsAt(text, position, '(') ? Parenthesized(text, ref position) : Factor(text, ref position);
        SkipSpaces(text, ref position);

        // W/m·K could be W/(m·K) or W·K/m, and W/m/K is not written.
        return below is null || position != text.Length ? null : above.Value.Quotient(below.Value);
    }

    private QuantityDimension? Parenthesized(string text, ref int position)
    {
        position++;
        SkipSpaces(text, ref position);
        QuantityDimension? product = Product(text, ref position);
        SkipSpaces(text, ref position);
        if (product is null || !IsAt(text, position, ')'))
        {
            return null;
        }

        position++;
        return product;
    }

    // product := factor {separator factor}, a space between two symbols being a separator, as the SI writes N m.
    private QuantityDimension? Product(string text, ref int position)
    {
        QuantityDimension product = QuantityDimension.None;
        for (;;)
        {
            QuantityDimension? factor = Factor(text, ref position);
            QuantityDimension? next = factor is null ? null : product.Product(factor.Value);
            if (next is null)
            {
                return null;
            }

            product = next.Value;
            int separator = position;
            SkipSpaces(text, ref separator);
            if (separator < text.Length && IsSeparator(text[separator]))
            {
                position = separator + 1;
                SkipSpaces(text, ref position);
            }
            else if (separator > position && separator < text.Length && IsSymbolCharacter(text[separator]))
            {
                position = separator;
            }
            else
            {
                return product;
            }
        }
    }

    // factor := symbol [superscript | "^" (integer | "(" integer ["/" integer] ")")]
    private QuantityDimension? Factor(string text, ref int position)
    {
        int start = position;
        while (position < text.Length && IsSymbolCharacter(text[position]))
        {
            position++;
        }

        QuantityDimension? symbol = Symbol(text[start..position]);
        if (symbol is null)
        {
            return null;
        }

        if (IsAt(text, position, '⁻') || (position < text.Length && SuperscriptDigit(text[position]) >= 0))
        {
            long? power = Superscript(text, ref position);
            return power is null ? null : symbol.Value.Power(power.Value, 1);
        }

        if (!IsAt(text, position, '^'))
        {
            return symbol;
        }

        position++;
        bool parenthesized = IsAt(text, position, '(');
        if (parenthesized)
        {
            position++;
        }

        long? numerator = Integer(text, ref position);
        long? denominator = 1;
        if (parenthesized && IsAt(text, position, '/'))
        {
            position++;
            denominator = Integer(text, ref position);
        }

        if (numerator is null || denominator is null || denominator.Value <= 0 || (parenthesized && !IsAt(text, position, ')')))
        {
            return null;
        }

        if (parenthesized)
        {
            position++;
        }

        return symbol.Value.Power(numerator.Value, denominator.Value);
    }

    // An application's symbol whole, then a symbol of the SI whole, then a prefix and a symbol of the SI that takes one.
    private QuantityDimension? Symbol(string symbol)
    {
        if (_symbols.TryGetValue(symbol, out QuantityDimension dimension))
        {
            return dimension;
        }

        QuantityDimension? standard = Standard(symbol);
        if (standard is not null || symbol.Length < 2)
        {
            return standard;
        }

        int prefix = symbol.Length > 2 && symbol.StartsWith("da", StringComparison.Ordinal) ? 2 : 1;
        string unit = symbol[prefix..];
        return IsPrefix(symbol[..prefix]) && TakesPrefix(unit) ? Standard(unit) : null;
    }
}
