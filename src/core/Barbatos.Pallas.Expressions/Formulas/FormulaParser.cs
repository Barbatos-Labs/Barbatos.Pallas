// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Text;

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Reads a formula: named numbers, lists, tables and keys combined by operators of standard precedence and by functions,
/// as the rules of a design code or an accounting policy write them (docs/FORMULAS.md).
/// </summary>
/// <remarks>
/// <para>
/// The calculator's language, Canonical Linear Syntax, reads <c>2a</c> as a product and <c>6÷2(1+2)</c> by the
/// calculator's priorities, and its variables are single letters. A formula of a design rule is read as the standard it
/// comes from prints it, and a reading that differs from its author's is a wrong result, so a formula has names of any
/// length, no implicit multiplication and the precedence of mathematics:
/// </para>
/// <code>
/// expression := term (("+" | "-") term)*
/// term       := unary (("*" | "/") unary)*
/// unary      := "-" unary | power                     -x^2 is -(x^2)
/// power      := primary ("^" unary)?                  a^b^c is a^(b^c), 2^-1 is 2^(-1)
/// primary    := number | name | call | "(" expression ")"
/// call       := function "(" argument ("," argument)* ")"
/// </code>
/// <para>
/// <c>×</c>, <c>·</c> and <c>⋅</c> are read as <c>*</c>, <c>÷</c> as <c>/</c> and <c>−</c> (U+2212) as <c>-</c>. A name is
/// a letter or <c>_</c>, followed by letters, digits, <c>_</c>, subscript digits, combining marks and primes: any letter
/// of Unicode, so a name is written as the standard prints it, <c>γ_f</c>, <c>h₀</c>, <c>x̄</c>, <c>A′s</c>. A number has
/// digits on both sides of its decimal point, which is <c>.</c>, and may be followed by a power of ten, <c>2.5e-3</c>.
/// Names and function names are case-sensitive.
/// </para>
/// <para>Reading never throws for bad text: it stops at the first error and reports it with its span.</para>
/// </remarks>
public static class FormulaParser
{
    /// <summary>The most levels the tree of a formula may have; a deeper formula is <see cref="FormulaErrorCode.TooDeep"/>.</summary>
    /// <remarks>
    /// A tree is printed and evaluated by recursion, so its depth is bounded on every platform rather than by the thread's
    /// stack: 256 levels hold parentheses nested far beyond any design formula and a chain of 255 operators, where a longer
    /// sum is <c>sum</c> of a list.
    /// </remarks>
    public const int MaxDepth = 256;

    /// <summary>Reads a formula.</summary>
    /// <param name="text">The text of the formula. It is normalized to Unicode form C first.</param>
    /// <param name="syntax">The functions the formula may call; <see cref="FormulaSyntax.Standard"/> when omitted.</param>
    /// <returns>The tree and the names it uses, or the first error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <see langword="null"/>.</exception>
    public static FormulaParseResult Parse(string text, FormulaSyntax? syntax = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new FormulaReader(Normalize(text), syntax ?? FormulaSyntax.Standard).Read();
    }

    private static string Normalize(string text)
    {
        try
        {
            return text.IsNormalized(NormalizationForm.FormC) ? text : text.Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            // Invalid UTF-16 (a lone surrogate) cannot be normalized; the reader reports it as an unexpected character.
            return text;
        }
    }
}
