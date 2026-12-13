// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// A formula as it is drawn, written by <see cref="FormulaPrinter.Layout"/>: rows of text, fractions, powers, roots and
/// fences, the way a standard typesets it.
/// </summary>
/// <remarks>
/// <para>
/// The layout says what goes where and leaves fonts, sizes and lines to the program that draws it. It is built from the
/// same tree that is evaluated, so a drawing can never show a formula other than the one calculated, and its text is word
/// for word what <see cref="FormulaPrinter.PrintMath"/> writes, except where the drawing makes a sign unneeded: a
/// quotient is a <see cref="FormulaFraction"/> without its <c>/</c>, and the parentheses written around a whole numerator,
/// denominator, exponent or root are dropped, being drawn already. A symbol is drawn in the runs the notation gives,
/// part of it set as a subscript (<see cref="FormulaNotation.DrawnSymbol"/>).
/// </para>
/// <para>
/// Every box knows the part of the formula it draws (<see cref="Node"/>), so that a drawing can say what is under the
/// pointer, mark the part an error or a step is about, and tell a name from the value written in its place.
/// </para>
/// <para>The set of layouts is closed, so a <c>switch</c> over them is complete.</para>
/// </remarks>
public abstract class FormulaLayout
{
    private protected FormulaLayout(FormulaNode node)
    {
        Node = node;
    }

    /// <summary>Gets the part of the formula the box draws.</summary>
    /// <remarks>
    /// <para>
    /// A name, a number and a part already calculated are drawn as boxes of their own node, signs and fences included:
    /// the symbol <c>h0</c> or the value written in its place, the 2.5, × and 10³ of <c>2.5e3</c>. An operation is drawn
    /// as a box of its node that holds the boxes of its operands: the row <c>a + b</c>, the fraction, the power, the root,
    /// the bars of <c>abs</c>, the name, parentheses and separators of a function. A value of a list that <c>sum</c> adds
    /// up is a box of the list's name, and a row of a table one of the call <c>table(T, k)</c>.
    /// </para>
    /// <para>
    /// The boxes that draw a part of the formula are those whose node lies within it, its
    /// <see cref="FormulaNode.Span"/> holding theirs (<see cref="SourceSpan.Contains"/>): rows are merged, so in
    /// <c>a × b × c</c> the two products share one row, and <c>a × b</c> is the three boxes of its span. That is how a
    /// drawing marks the part an error is about (<c>FormulaError.Node</c>, in Barbatos.Pallas.Engine) or a step
    /// calculates, within the layout of one formula: spans index into the text of a formula.
    /// </para>
    /// </remarks>
    public FormulaNode Node { get; }
}
