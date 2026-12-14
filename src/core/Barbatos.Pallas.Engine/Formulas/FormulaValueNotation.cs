// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Frozen;
using System.Collections.Immutable;
using Barbatos.Pallas.Expressions;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// A <see cref="FormulaNotation"/> that writes the values of <see cref="FormulaBindings"/> in place of the names they are
/// bound to, as a calculation is shown to be checked: <c>M / (b × h0²)</c> becomes <c>60 / (0.22 × 0.36²)</c>.
/// </summary>
/// <remarks>
/// A name that is not bound is written as its symbol. How names and numbers read otherwise is the notation it is given,
/// <see cref="FormulaNotation.Default"/> when none is.
/// </remarks>
public sealed class FormulaValueNotation : FormulaNotation
{
    private readonly FormulaBindings _bindings;
    private readonly Func<string, Value, string> _format;
    private readonly FormulaNotation _notation;

    /// <summary>Initializes a notation that writes each value in a number format of the calculator.</summary>
    /// <param name="bindings">The values.</param>
    /// <param name="format">The number format: <see cref="NumberFormat.Fix(int)"/> for a fixed count of decimals, <see cref="NumberFormat.Norm1"/> for ten significant digits.</param>
    /// <param name="notation">How names and numbers read; <see cref="FormulaNotation.Default"/> when omitted.</param>
    /// <exception cref="ArgumentNullException"><paramref name="bindings"/> is <see langword="null"/>.</exception>
    /// <remarks>A negative value is written with the sign the printer writes, <c>−</c> (U+2212).</remarks>
    public FormulaValueNotation(FormulaBindings bindings, NumberFormat format, FormulaNotation? notation = null)
        : this(bindings, (_, value) => Signed(NumberText.Format(value, format)), notation)
    {
    }

    /// <summary>Initializes a notation that writes each value as a function says.</summary>
    /// <param name="bindings">The values.</param>
    /// <param name="format">
    /// Writes a value, given the name it is bound to: for an element of a list, the list's; for a row, the table's. A
    /// name is all a format needs to know the quantity, and so the unit and the decimals, of a value.
    /// </param>
    /// <param name="notation">How names and numbers read; <see cref="FormulaNotation.Default"/> when omitted.</param>
    /// <exception cref="ArgumentNullException"><paramref name="bindings"/> or <paramref name="format"/> is <see langword="null"/>.</exception>
    public FormulaValueNotation(FormulaBindings bindings, Func<string, Value, string> format, FormulaNotation? notation = null)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(format);
        _bindings = bindings;
        _format = format;
        _notation = notation ?? Default;
    }

    /// <inheritdoc/>
    public override string ArgumentSeparator => _notation.ArgumentSeparator;

    /// <inheritdoc/>
    public override string Symbol(FormulaName name) => _notation.Symbol(name);

    /// <inheritdoc/>
    public override IReadOnlyList<FormulaSymbolPart>? DrawnSymbol(FormulaName name) => _notation.DrawnSymbol(name);

    /// <inheritdoc/>
    public override string Table(FormulaName table, FormulaName key) => _notation.Table(table, key);

    /// <inheritdoc/>
    public override string Number(FormulaNumber number) => _notation.Number(number);

    /// <summary>Returns the value bound to a name, written by the format, or <see langword="null"/> when it is not bound.</summary>
    /// <param name="name">The name, of role <see cref="FormulaNameRole.Number"/>.</param>
    /// <returns>The value as text, or <see langword="null"/>.</returns>
    public override FormulaValueText? ValueOf(FormulaName name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _bindings.TryGetNumber(name.Name, out Value value) ? Text(name.Name, value) : null;
    }

    /// <summary>Returns the values of the list bound to a name, written by the format, or <see langword="null"/> when it is not bound.</summary>
    /// <param name="list">The name of the list, of role <see cref="FormulaNameRole.List"/>.</param>
    /// <returns>The values as text, or <see langword="null"/>.</returns>
    public override IReadOnlyList<FormulaValueText>? ValuesOf(FormulaName list)
    {
        ArgumentNullException.ThrowIfNull(list);
        if (!_bindings.TryGetList(list.Name, out ImmutableArray<Value> values))
        {
            return null;
        }

        return [.. values.Select(value => Text(list.Name, value))];
    }

    /// <summary>Returns the row of a table that the key picks, written by the format, or <see langword="null"/> when there is none.</summary>
    /// <param name="table">The name of the table.</param>
    /// <param name="key">The name of the key.</param>
    /// <returns>The value as text, or <see langword="null"/> when the table or the key is not bound or the table has no such row.</returns>
    public override FormulaValueText? RowOf(FormulaName table, FormulaName key)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(key);
        if (!_bindings.TryGetTable(table.Name, out FrozenDictionary<string, Value>? rows))
        {
            return null;
        }

        if (!_bindings.TryGetKey(key.Name, out string? text))
        {
            return null;
        }

        return rows.TryGetValue(text, out Value value) ? Text(table.Name, value) : null;
    }

    /// <summary>A number's text with the sign the printer writes, <c>−</c> (U+2212), for the hyphen of a format.</summary>
    internal static string Signed(string text) => text.StartsWith('-') ? "−" + text[1..] : text;

    private FormulaValueText Text(string name, Value value) => new(_format(name, value), FormulaComputation.IsNegative(value));
}
