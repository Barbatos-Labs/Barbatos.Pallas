// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Why the text of a formula cannot be read (docs/FORMULAS.md §2).
/// </summary>
public enum FormulaErrorCode
{
    /// <summary>The text is empty or white space.</summary>
    Empty = 0,

    /// <summary>A character has no place in a formula: a comparison such as <c>&lt;</c> or <c>=</c>, a <c>;</c>, a <c>$</c>.</summary>
    UnexpectedCharacter = 1,

    /// <summary>A number, a name or a <c>(</c> is missing: <c>a+</c>, <c>*b</c>, <c>()</c>, <c>max(a,)</c>.</summary>
    MissingOperand = 2,

    /// <summary>
    /// Two operands stand side by side: <c>2a</c>, <c>2(a+b)</c>, <c>(a)(b)</c>, <c>a b</c>. A formula has no implicit
    /// multiplication: the product is written with <c>*</c>.
    /// </summary>
    MissingOperator = 3,

    /// <summary>
    /// A number is not written as one: <c>1.</c>, <c>.5</c>, <c>1.2.3</c>, <c>1e</c>, <c>1e+</c>, or a power of ten beyond
    /// the range of <see cref="int"/>.
    /// </summary>
    InvalidNumber = 4,

    /// <summary>A <c>(</c> is not closed before the text ends.</summary>
    MissingClosingParenthesis = 5,

    /// <summary>A <c>)</c> closes nothing.</summary>
    UnmatchedClosingParenthesis = 6,

    /// <summary>A <c>,</c> outside the arguments of a function, as in <c>0,5</c>: the decimal mark of a formula is <c>.</c>.</summary>
    MisplacedComma = 7,

    /// <summary>
    /// A name followed by <c>(</c> is not a function the syntax allows: <c>foo(x)</c>, or <c>k(a+b)</c> written for
    /// <c>k*(a+b)</c>.
    /// </summary>
    UnknownFunction = 8,

    /// <summary>The name of a function stands without its arguments: <c>sqrt</c>.</summary>
    FunctionNotCalled = 9,

    /// <summary>A function is given too few or too many arguments: <c>sqrt(a,b)</c>, <c>max(a)</c>.</summary>
    WrongArgumentCount = 10,

    /// <summary>An argument that names a list, a table or a key is anything but a name: <c>sum(L+1)</c>, <c>sum(2)</c>.</summary>
    NameExpected = 11,

    /// <summary>
    /// The tree of the formula would be deeper than <see cref="FormulaParser.MaxDepth"/> levels: parentheses, signs and
    /// powers nested that deep, or a chain of that many operators.
    /// </summary>
    TooDeep = 12,
}
