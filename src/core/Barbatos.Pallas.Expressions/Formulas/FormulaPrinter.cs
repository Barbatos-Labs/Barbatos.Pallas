// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Globalization;
using System.Text;

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Writes the tree of a formula back as text in canonical form, as text in the notation of mathematics, or as a layout to
/// draw (docs/FORMULAS.md §3).
/// </summary>
/// <remarks>
/// <para>
/// The three come from the one tree that is evaluated, so what is printed or drawn is always what is calculated. The
/// parentheses the author wrote are kept, needed or not, because a formula is printed for an engineer to check against
/// the standard it comes from, and a number keeps the decimals it was written with.
/// </para>
/// <para>
/// Printing never throws for a tree: every tree comes from <see cref="FormulaParser"/>, whose depth limit keeps the
/// recursion of the printers within any thread's stack.
/// </para>
/// </remarks>
public static class FormulaPrinter
{
    /// <summary>Writes a formula in canonical form: <c>M/(b*h0^2)</c>.</summary>
    /// <param name="formula">The formula.</param>
    /// <returns>The canonical text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="formula"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// One text per tree, whatever the spacing and the spelling of the operators: <c>a × b</c> and <c>a*b</c> are both
    /// <c>a*b</c>, while <c>(a*b)</c> keeps its parentheses. Numbers are written as their significand and power of ten,
    /// <c>007.50E+03</c> as <c>7.50e3</c>. The text reads back as the same tree, so it can stand for the formula where
    /// a change of the formula must be told from a change of its spacing: a fingerprint, a stored copy, a comparison.
    /// </remarks>
    public static string Print(FormulaNode formula)
    {
        ArgumentNullException.ThrowIfNull(formula);
        StringBuilder text = new();
        Canonical(formula, text);
        return text.ToString();
    }

    /// <summary>Writes a formula in the notation of mathematics: <c>M / (b × h0²)</c>, <c>√(a)</c>, <c>|x|</c>, <c>10⁶</c>.</summary>
    /// <param name="formula">The formula.</param>
    /// <param name="notation">How names and numbers read, and the values written in place of names and of parts already calculated; <see cref="FormulaNotation.Default"/> when omitted.</param>
    /// <returns>The text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="formula"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// <c>×</c> for a product, <c>/</c> for a quotient, <c>−</c> for a difference and a sign, a whole power raised as a
    /// superscript (<c>h0²</c>, <c>x⁻¹</c>) and any other with <c>^</c>, <c>√(…)</c> for <c>sqrt</c>, bars for <c>abs</c>,
    /// <c>Σ L</c> for <c>sum(L)</c>, and the other functions by name: <c>max(a, b)</c>. A number written <c>1e6</c> reads
    /// 10⁶, and <c>2.5e3</c> 2.5 × 10³.
    /// </remarks>
    public static string PrintMath(FormulaNode formula, FormulaNotation? notation = null)
    {
        ArgumentNullException.ThrowIfNull(formula);
        return new FormulaMathWriter(notation ?? FormulaNotation.Default).Write(formula);
    }

    /// <summary>Lays a formula out to be drawn: quotients as fractions, powers raised, roots under their sign.</summary>
    /// <param name="formula">The formula.</param>
    /// <param name="notation">How names and numbers read, and the values written in place of names and of parts already calculated; <see cref="FormulaNotation.Default"/> when omitted.</param>
    /// <returns>The layout.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="formula"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// The words are those of <see cref="PrintMath"/>, except where drawing makes a sign unneeded: a quotient is a
    /// <see cref="FormulaFraction"/>, a power a <see cref="FormulaPower"/>, a square root a <see cref="FormulaRoot"/>, and
    /// the parentheses written around a whole numerator, denominator, exponent, root or absolute value are dropped. A
    /// quotient inside an exponent stays on one line.
    /// </remarks>
    public static FormulaLayout Layout(FormulaNode formula, FormulaNotation? notation = null)
    {
        ArgumentNullException.ThrowIfNull(formula);
        return new FormulaLayoutBuilder(notation ?? FormulaNotation.Default).Build(formula);
    }

    private static void Canonical(FormulaNode node, StringBuilder text)
    {
        switch (node)
        {
            case FormulaNumber number:
                text.Append(number.Significand);
                if (number.Exponent.HasValue)
                {
                    text.Append('e').Append(number.Exponent.Value.ToString(CultureInfo.InvariantCulture));
                }

                break;
            case FormulaName name:
                text.Append(name.Name);
                break;
            case FormulaGroup group:
                text.Append('(');
                Canonical(group.Inner, text);
                text.Append(')');
                break;
            case FormulaNegation negation:
                text.Append('-');
                Canonical(negation.Operand, text);
                break;
            case FormulaBinary binary:
                Canonical(binary.Left, text);
                text.Append(Symbol(binary.Operator));
                Canonical(binary.Right, text);
                break;
            case FormulaCall call:
                text.Append(call.Function.Name).Append('(');
                for (int index = 0; index < call.Arguments.Length; index++)
                {
                    if (index > 0)
                    {
                        text.Append(',');
                    }

                    Canonical(call.Arguments[index], text);
                }

                text.Append(')');
                break;
        }
    }

    private static char Symbol(FormulaOperator @operator) => @operator switch
    {
        FormulaOperator.Add => '+',
        FormulaOperator.Subtract => '-',
        FormulaOperator.Multiply => '*',
        FormulaOperator.Divide => '/',
        _ => '^',
    };
}
