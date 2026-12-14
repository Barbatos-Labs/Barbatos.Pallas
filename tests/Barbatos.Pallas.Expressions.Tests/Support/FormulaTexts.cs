// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Globalization;
using System.Text;
using CsCheck;

namespace Barbatos.Pallas.Expressions.Tests.Support;

/// <summary>
/// CsCheck generators of formula texts that read, written the ways an author writes them: any spacing, the signs of
/// mathematics beside those of a keyboard, names of a standard in any script, and the parentheses one puts or leaves out.
/// </summary>
/// <remarks>
/// A formula is built as text, operand by operator by operand, so that the reader decides the tree: every operand is a
/// formula, and a formula followed by an operator and a formula is one.
/// </remarks>
internal static class FormulaTexts
{
    private const int Depth = 4;

    /// <summary>Names a standard prints, and names a reader might take for a number, a power or a function.</summary>
    public static readonly string[] Names = ["a", "b", "h0", "h₀", "γ_f", "x̄", "A′s", "ρ_min", "e", "E1", "sin1", "maxima", "N", "ζ", "_k"];

    /// <summary>Numbers as written: leading and trailing zeros, powers of ten, more digits than a decimal holds.</summary>
    public static readonly string[] Numbers = ["0", "1", "2", "10", "0.5", "1.25", "007.50", "1e6", "2.5e-3", "1E+3", "3.0e0", "123456789012345678901234567890"];

    private static readonly string[] Operators = ["+", "-", "*", "/", "^", "×", "÷", "−", "·"];

    private static readonly string[] Spaces = ["", "", " ", "  ", "\t"];

    private static readonly string[] OneArgument = ["abs", "sqrt", "floor", "ceil", "exp", "ln", "log", "sin", "cos", "tan", "asin", "acos", "atan"];

    /// <summary>Gets formula texts that read.</summary>
    public static Gen<string> Formula { get; } = Build();

    private static Gen<string> Build()
    {
        Gen<string> leaf = Gen.Frequency((3, Gen.OneOfConst(Numbers)), (4, Gen.OneOfConst(Names)));
        Gen<string> formula = leaf;
        for (int depth = 1; depth <= Depth; depth++)
        {
            Gen<string> sub = formula;
            formula = Gen.Frequency(
                (3, leaf),
                (5, Gen.Select(sub, Gen.OneOfConst(Operators), Gen.OneOfConst(Spaces), sub, (left, sign, space, right) => left + space + sign + space + right)),
                (1, Gen.Select(Gen.OneOfConst("-", "−", "- "), sub, (sign, operand) => sign + operand)),
                (2, Gen.Select(Gen.OneOfConst(Spaces), sub, (space, inner) => "(" + space + inner + space + ")")),
                (2, Gen.Select(Gen.OneOfConst(OneArgument), sub, (function, argument) => function + "(" + argument + ")")),
                (1, Gen.Select(Gen.OneOfConst("min", "max"), sub.Array[2, 4], (function, arguments) => function + "(" + string.Join(", ", arguments) + ")")),
                (1, Gen.OneOfConst("sum(L)", "sum( Δs )", "table(T, k)", "table(Cover,exposure)")));
        }

        return formula;
    }

    /// <summary>
    /// The tree of a formula with every operation in parentheses and every group in brackets, and each number as its
    /// value is written, significand and power of ten: what two readings must agree on.
    /// </summary>
    public static string Shape(FormulaNode node)
    {
        StringBuilder text = new();
        Append(node, text);
        return text.ToString();
    }

    private static void Append(FormulaNode node, StringBuilder text)
    {
        switch (node)
        {
            case FormulaNumber number:
                text.Append(number.Significand);
                if (number.Exponent is int exponent)
                {
                    text.Append('e').Append(exponent.ToString(CultureInfo.InvariantCulture));
                }

                break;
            case FormulaName name:
                text.Append(name.Name);
                if (name.Role != FormulaNameRole.Number)
                {
                    text.Append(':').Append(name.Role);
                }

                break;
            case FormulaGroup group:
                text.Append('[');
                Append(group.Inner, text);
                text.Append(']');
                break;
            case FormulaNegation negation:
                text.Append("(-");
                Append(negation.Operand, text);
                text.Append(')');
                break;
            case FormulaBinary binary:
                text.Append('(');
                Append(binary.Left, text);
                text.Append(binary.Operator switch
                {
                    FormulaOperator.Add => '+',
                    FormulaOperator.Subtract => '-',
                    FormulaOperator.Multiply => '*',
                    FormulaOperator.Divide => '/',
                    _ => '^',
                });
                Append(binary.Right, text);
                text.Append(')');
                break;
            case FormulaCall call:
                text.Append(call.Function.Name).Append('(');
                for (int index = 0; index < call.Arguments.Length; index++)
                {
                    if (index > 0)
                    {
                        text.Append(',');
                    }

                    Append(call.Arguments[index], text);
                }

                text.Append(')');
                break;
            default:
                throw new InvalidOperationException("A node of an unknown kind: " + node.GetType().Name);
        }
    }
}
