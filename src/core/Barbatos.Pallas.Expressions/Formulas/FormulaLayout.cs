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
/// denominator, exponent or root are dropped, being drawn already.
/// </para>
/// <para>The set of layouts is closed, so a <c>switch</c> over them is complete.</para>
/// </remarks>
public abstract class FormulaLayout
{
    private protected FormulaLayout()
    {
    }
}
