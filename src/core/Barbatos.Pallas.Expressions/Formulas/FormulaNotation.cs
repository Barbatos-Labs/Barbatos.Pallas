// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// What <see cref="FormulaPrinter.PrintMath"/> and <see cref="FormulaPrinter.Layout"/> cannot know from the tree: how each
/// name and each written number reads, which part of a symbol is drawn as a subscript, what separates the arguments of a
/// function, and, for a formula printed with its values, the value that stands in place of each name and of each part
/// already calculated.
/// </summary>
/// <remarks>
/// <para>
/// The tree knows a name as it was written, <c>gamma_f</c>, and a number as text, <c>1000</c>. A rule pack knows that the
/// name reads <c>γf</c> on a calculation sheet and a locale that the number reads <c>1 000</c>, and that a comma is its
/// decimal mark, which makes <c>; </c> the separator of arguments, and a standard that <c>γf</c> is drawn γ with a
/// subscript f (<see cref="DrawnSymbol"/>). A notation says so by overriding these members;
/// <see cref="Default"/> writes every name and number as written and separates arguments with <c>, </c>.
/// </para>
/// <para>
/// A formula is printed with its values, as a calculation is shown to be checked, by a notation that returns a value for
/// a name: <see cref="ValueOf"/>, <see cref="ValuesOf"/> and <see cref="RowOf"/>. The printer writes a negative value in
/// parentheses wherever it stands next to an operator, <c>10 − (−5)</c>, and a name it gets no value for as a symbol. The
/// engine's notation of bound values is <c>FormulaValueNotation</c>, in Barbatos.Pallas.Engine.
/// </para>
/// <para>
/// A formula is printed reduced, as a calculation sheet shows the stages of a long calculation, by a notation that returns
/// a value for a part already calculated: <see cref="ResultOf"/>. The engine's notation of the steps of a calculation is
/// <c>FormulaStepNotation</c>.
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

    /// <summary>
    /// Returns how the symbol of a name is drawn by <see cref="FormulaPrinter.Layout"/>: in runs, each on the line or set
    /// lower as a subscript; or <see langword="null"/> to draw <see cref="Symbol"/> on the line.
    /// </summary>
    /// <param name="name">The name, of role <see cref="FormulaNameRole.Number"/> or <see cref="FormulaNameRole.List"/>.</param>
    /// <returns>The runs in order, <c>h</c> and a subscript <c>0</c> for <c>h0</c>; by default <see langword="null"/>.</returns>
    /// <remarks>
    /// A standard sets part of a symbol lower, h₀ or <c>M_Ed</c>, and the text of <see cref="Symbol"/> cannot say which
    /// part: a notation that knows says so here, and keeps the two alike, since <see cref="FormulaPrinter.PrintMath"/>
    /// writes <see cref="Symbol"/>. Each run is drawn as a <see cref="FormulaAtom"/> of kind
    /// <see cref="FormulaAtomKind.Symbol"/> or <see cref="FormulaAtomKind.Subscript"/>, the runs of one name side by side
    /// in a row; a run with no text is no run, and a name with no run that has text is drawn as <see cref="Symbol"/>.
    /// </remarks>
    public virtual IReadOnlyList<FormulaSymbolPart>? DrawnSymbol(FormulaName name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return null;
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

    /// <summary>
    /// Returns the value to write in place of a part of the formula that has been calculated, or <see langword="null"/> to
    /// write the part as it is.
    /// </summary>
    /// <param name="part">A part of the formula, the whole formula included: an operation, a call, a group, a name or a number.</param>
    /// <returns>The value as text; by default <see langword="null"/>.</returns>
    /// <remarks>
    /// The printer asks for every part before writing it, from the whole formula down, so that a formula is printed
    /// reduced stage by stage, as a calculation sheet shows a long calculation: <c>1 − √(1 − 2 × 0.183)</c>, then
    /// <c>1 − √(1 − 0.366)</c>, then <c>1 − 0.796</c>. A value takes the place of the whole part, parentheses included,
    /// and is put in parentheses where it is negative next to an operator, as the value of a name is. A whole number raised
    /// as a superscript, <c>h0²</c>, is notation and is not asked for. The engine's notation of the steps of a calculation
    /// is <c>FormulaStepNotation</c>, in Barbatos.Pallas.Engine.
    /// </remarks>
    public virtual FormulaValueText? ResultOf(FormulaNode part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return null;
    }
}
