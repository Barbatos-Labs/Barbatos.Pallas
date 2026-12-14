// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Globalization;
using System.Text;

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Writes a formula in the notation of mathematics for <see cref="FormulaPrinter.PrintMath"/>.
/// </summary>
/// <remarks>
/// A node is written either on its own - the whole formula, a function argument, what parentheses or a root hold - or
/// next to an operator, where a negative value written in place of a name goes in parentheses: <c>10 − (−5)</c>, not
/// <c>10 − −5</c>.
/// </remarks>
internal sealed class FormulaMathWriter
{
    public const string Plus = " + ";
    public const string Difference = " − ";
    public const string Times = " × ";
    public const string Over = " / ";
    public const string Minus = "−";
    public const string Sigma = "Σ ";
    public const string TenTo = "10";

    private const char Negative = '−';
    private const string Superscripts = "⁰¹²³⁴⁵⁶⁷⁸⁹";
    private const char SuperscriptMinus = '⁻';

    private readonly FormulaNotation _notation;
    private readonly StringBuilder _text = new();

    public FormulaMathWriter(FormulaNotation notation)
    {
        _notation = notation;
    }

    /// <summary>The digits of a power of ten, without its sign: 6 for 1e-6.</summary>
    public static string Magnitude(int exponent) => exponent.ToString(CultureInfo.InvariantCulture).TrimStart('-');

    /// <summary>What parentheses hold, where the drawing or the sign already groups it: √((a + b)) would print them twice.</summary>
    public static FormulaNode Unwrapped(FormulaNode node) => node switch
    {
        FormulaGroup group => group.Inner,
        _ => node,
    };

    /// <summary>The digits of a whole number written without a power of ten, or <see langword="null"/>: such a power is raised as a superscript.</summary>
    public static string? WholeNumber(FormulaNode node) => node switch
    {
        FormulaNumber { Exponent: null, FractionDigits: 0 } number => number.Significand,
        _ => null,
    };

    public string Write(FormulaNode formula)
    {
        Node(formula, inside: false);
        return _text.ToString();
    }

    private void Node(FormulaNode node, bool inside)
    {
        // A part already calculated is written as its value (FormulaNotation.ResultOf).
        FormulaValueText? result = _notation.ResultOf(node);
        if (result is not null)
        {
            Value(result, inside);
            return;
        }

        switch (node)
        {
            case FormulaNumber number:
                Number(number);
                break;
            case FormulaName name:
                Name(name, inside);
                break;
            case FormulaGroup group:
                _text.Append('(');
                Node(group.Inner, inside: false);
                _text.Append(')');
                break;
            case FormulaNegation negation:
                _text.Append(Negative);
                Node(negation.Operand, inside: true);
                break;
            case FormulaBinary binary:
                Binary(binary);
                break;
            case FormulaCall call:
                Call(call, inside);
                break;
        }
    }

    private void Number(FormulaNumber number)
    {
        string digits = _notation.Number(number);
        if (!number.Exponent.HasValue)
        {
            _text.Append(digits);
            return;
        }

        // 1e6 reads 10⁶, and 2.5e3 reads 2.5 × 10³.
        if (number.Significand != "1")
        {
            _text.Append(digits).Append(Times);
        }

        int exponent = number.Exponent.Value;
        _text.Append(TenTo);
        Superscript(Magnitude(exponent), negative: exponent < 0);
    }

    private void Name(FormulaName name, bool inside)
    {
        FormulaValueText? value = _notation.ValueOf(name);
        if (value is null)
        {
            _text.Append(_notation.Symbol(name));
            return;
        }

        Value(value, inside);
    }

    private void Value(FormulaValueText value, bool inside)
    {
        bool fenced = inside && value.IsNegative;
        if (fenced)
        {
            _text.Append('(');
        }

        _text.Append(value.Text);
        if (fenced)
        {
            _text.Append(')');
        }
    }

    private void Binary(FormulaBinary binary)
    {
        Node(binary.Left, inside: true);
        if (binary.Operator == FormulaOperator.Power)
        {
            Exponent(binary.Right);
            return;
        }

        _text.Append(binary.Operator switch
        {
            FormulaOperator.Add => Plus,
            FormulaOperator.Subtract => Difference,
            FormulaOperator.Multiply => Times,
            _ => Over,
        });
        Node(binary.Right, inside: true);
    }

    // A whole number raised reads as a superscript, h0² and x⁻¹; any other exponent keeps its caret, x^(3 / 4).
    private void Exponent(FormulaNode exponent)
    {
        string? whole = WholeNumber(exponent);
        string? negated = exponent switch
        {
            FormulaNegation negation => WholeNumber(negation.Operand),
            _ => null,
        };

        if (whole is not null)
        {
            Superscript(whole, negative: false);
        }
        else if (negated is not null)
        {
            Superscript(negated, negative: true);
        }
        else
        {
            _text.Append('^');
            Node(exponent, inside: true);
        }
    }

    private void Superscript(string digits, bool negative)
    {
        if (negative)
        {
            _text.Append(SuperscriptMinus);
        }

        foreach (char digit in digits)
        {
            _text.Append(Superscripts[digit - '0']);
        }
    }

    private void Call(FormulaCall call, bool inside)
    {
        switch (call.Function.Name)
        {
            case "abs":
                _text.Append('|');
                Node(Unwrapped(call.Arguments[0]), inside: false);
                _text.Append('|');
                break;
            case "sqrt":
                _text.Append("√(");
                Node(Unwrapped(call.Arguments[0]), inside: false);
                _text.Append(')');
                break;
            case "sum":
                Sum((FormulaName)call.Arguments[0]);
                break;
            case "table":
                Row((FormulaName)call.Arguments[0], (FormulaName)call.Arguments[1], inside);
                break;
            default:
                _text.Append(call.Function.Name).Append('(');
                for (int index = 0; index < call.Arguments.Length; index++)
                {
                    if (index > 0)
                    {
                        _text.Append(_notation.ArgumentSeparator);
                    }

                    Node(call.Arguments[index], inside: false);
                }

                _text.Append(')');
                break;
        }
    }

    private void Sum(FormulaName list)
    {
        IReadOnlyList<FormulaValueText>? values = _notation.ValuesOf(list);
        if (values is null)
        {
            _text.Append(Sigma).Append(_notation.Symbol(list));
            return;
        }

        if (values.Count == 0)
        {
            _text.Append(_notation.Number(FormulaNumber.Zero(list.Span)));
            return;
        }

        _text.Append('(');
        for (int index = 0; index < values.Count; index++)
        {
            if (index > 0)
            {
                _text.Append(Plus);
            }

            Value(values[index], inside: true);
        }

        _text.Append(')');
    }

    private void Row(FormulaName table, FormulaName key, bool inside)
    {
        FormulaValueText? value = _notation.RowOf(table, key);
        if (value is null)
        {
            _text.Append(_notation.Table(table, key));
            return;
        }

        Value(value, inside);
    }
}
