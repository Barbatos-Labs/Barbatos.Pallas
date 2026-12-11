// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// What <see cref="FormulaPrinter.PrintMath"/> and <see cref="FormulaPrinter.Layout"/> cannot know from the tree: how each
/// name and each written number reads, what separates the arguments of a function, and, for a formula printed with its
/// values, the value that stands in place of each name.
/// </summary>
/// <remarks>
/// <para>
/// The tree knows a name as it was written, <c>gamma_f</c>, and a number as text, <c>1000</c>. A rule pack knows that the
/// name reads <c>γf</c> on a calculation sheet and a locale that the number reads <c>1 000</c>, and that a comma is its
/// decimal mark, which makes <c>; </c> the separator of arguments. A notation says so by overriding these members;
/// <see cref="Default"/> writes every name and number as written and separates arguments with <c>, </c>.
/// </para>
/// <para>
/// A formula is printed with its values, as a calculation is shown to be checked, by a notation that returns a value for
/// a name: <see cref="ValueOf"/>, <see cref="ValuesOf"/> and <see cref="RowOf"/>. The printer writes a negative value in
/// parentheses wherever it stands next to an operator, <c>10 − (−5)</c>, and a name it gets no value for as a symbol. The
/// engine's notation of bound values is <c>FormulaValueNotation</c>, in Barbatos.Pallas.Engine.
/// </para>
/// </remarks>
public class FormulaNotation
{
    /// <summary>Initializes a notation that writes every name and number as written.</summary>
    protected FormulaNotation()
    {
    }

    /// <summary>Gets the notation that writes every name and number as written, and separates arguments with <c>, </c>.</summary>
    public static FormulaNotation Default { get; } = new();

    /// <summary>Gets the text between two arguments of a function: <c>, </c>; <c>; </c> where a comma is the decimal mark.</summary>
    public virtual string ArgumentSeparator => ", ";

    /// <summary>Returns how a name used as a number or as a list reads: by default the name as written.</summary>
    /// <param name="name">The name, of role <see cref="FormulaNameRole.Number"/> or <see cref="FormulaNameRole.List"/>.</param>
    /// <returns>The symbol: <c>γf</c> for <c>gamma_f</c>, as a rule pack prints it.</returns>
    public virtual string Symbol(FormulaName name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name.Name;
    }

    /// <summary>Returns how a row of a table, <c>table(T, k)</c>, reads: by default <c>T[k]</c>.</summary>
    /// <param name="table">The name of the table.</param>
    /// <param name="key">The name of the key.</param>
    /// <returns>The symbol of the row.</returns>
    public virtual string Table(FormulaName table, FormulaName key)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(key);
        return table.Name + "[" + key.Name + "]";
    }

    /// <summary>
    /// Returns how the digits of a number written in a formula read, without its power of ten: by default
    /// <see cref="FormulaNumber.Significand"/>, with the decimals it was written with.
    /// </summary>
    /// <param name="number">The number.</param>
    /// <returns>The digits: <c>0.50</c>, or <c>0,50</c> and <c>1 000</c> in a locale that writes them so.</returns>
    /// <remarks>The printer writes the power of ten itself: <c>1e6</c> as 10⁶, and <c>2.5e3</c> as these digits × 10³.</remarks>
    public virtual string Number(FormulaNumber number)
    {
        ArgumentNullException.ThrowIfNull(number);
        return number.Significand;
    }

    /// <summary>Returns the value to write in place of a name used as a number, or <see langword="null"/> to write its symbol.</summary>
    /// <param name="name">The name, of role <see cref="FormulaNameRole.Number"/>.</param>
    /// <returns>The value as text; by default <see langword="null"/>.</returns>
    public virtual FormulaValueText? ValueOf(FormulaName name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return null;
    }

    /// <summary>
    /// Returns the values to write in place of the sum of a list, <c>sum(L)</c>, or <see langword="null"/> to write
    /// <c>Σ L</c>.
    /// </summary>
    /// <param name="list">The name of the list, of role <see cref="FormulaNameRole.List"/>.</param>
    /// <returns>The values as text, written <c>(a + b + c)</c>, or <c>0</c> when there are none; by default <see langword="null"/>.</returns>
    public virtual IReadOnlyList<FormulaValueText>? ValuesOf(FormulaName list)
    {
        ArgumentNullException.ThrowIfNull(list);
        return null;
    }

    /// <summary>Returns the value to write in place of a row of a table, or <see langword="null"/> to write its symbol.</summary>
    /// <param name="table">The name of the table.</param>
    /// <param name="key">The name of the key.</param>
    /// <returns>The value as text; by default <see langword="null"/>.</returns>
    public virtual FormulaValueText? RowOf(FormulaName table, FormulaName key)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(key);
        return null;
    }
}
