// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// What a piece of text of a <see cref="FormulaLayout"/> is, so that a drawing sets each kind its own way: a symbol in
/// italics, a function name upright.
/// </summary>
public enum FormulaAtomKind
{
    /// <summary>The symbol of a name, or of a row of a table: <c>h0</c>, <c>γf</c>, <c>T[k]</c>.</summary>
    Symbol = 0,

    /// <summary>A number written in the formula, or the 10 and the power of a power of ten.</summary>
    Number = 1,

    /// <summary>An operator with the spaces around it, <c> × </c>, or a sign: <c>−</c>, <c>Σ </c>, the <c>/</c> of a raised quotient.</summary>
    Operator = 2,

    /// <summary>The name of a function written as a word: <c>max</c>, <c>ln</c>, <c>sin</c>.</summary>
    Word = 3,

    /// <summary>The text between two arguments of a function: <c>, </c>.</summary>
    Separator = 4,

    /// <summary>
    /// A value written in place of a name, of a row of a table or of a part already calculated, when the formula is drawn
    /// with its values or reduced.
    /// </summary>
    Value = 5,

    /// <summary>
    /// A part of a symbol set lower and smaller than the line, after the piece before it: the <c>0</c> of h₀, the
    /// <c>Ed</c> of <c>M_Ed</c> (<see cref="FormulaNotation.DrawnSymbol"/>).
    /// </summary>
    Subscript = 6,
}
