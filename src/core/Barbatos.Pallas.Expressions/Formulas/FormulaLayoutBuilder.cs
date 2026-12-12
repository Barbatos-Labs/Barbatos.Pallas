// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Immutable;

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Lays a formula out for <see cref="FormulaPrinter.Layout"/>, in the words of <see cref="FormulaMathWriter"/>.
/// </summary>
/// <remarks>
/// Two things are carried down the tree: whether the node is raised, inside an exponent, where a quotient stays on one
/// line; and whether it stands next to an operator, where a negative value is fenced, as in the text.
/// </remarks>
internal sealed class FormulaLayoutBuilder
{
    private const string RaisedOver = "/";

    private readonly FormulaNotation _notation;

    public FormulaLayoutBuilder(FormulaNotation notation)
    {
        _notation = notation;
    }

    public FormulaLayout Build(FormulaNode formula) => Node(formula, raised: false, inside: false);

    private static FormulaAtom Atom(string text, FormulaAtomKind kind) => new(text, kind);

    // Rows are merged, so that a row never holds another, and a row of one piece is that piece.
    private static FormulaLayout Row(params ReadOnlySpan<FormulaLayout> items)
    {
        ImmutableArray<FormulaLayout>.Builder flat = ImmutableArray.CreateBuilder<FormulaLayout>();
        foreach (FormulaLayout item in items)
        {
            switch (item)
            {
                case FormulaRow row:
                    flat.AddRange(row.Items);
                    break;
                default:
                    flat.Add(item);
                    break;
            }
        }

        return flat.Count == 1 ? flat[0] : new FormulaRow(flat.ToImmutable());
    }

    private static FormulaLayout Value(FormulaValueText value, bool inside)
    {
        FormulaAtom atom = Atom(value.Text, FormulaAtomKind.Value);
        return inside && value.IsNegative ? new FormulaFence("(", atom, ")") : atom;
    }

    private static FormulaAtom Sign(FormulaOperator @operator) => Atom(
        @operator switch
        {
            FormulaOperator.Add => FormulaMathWriter.Plus,
            FormulaOperator.Subtract => FormulaMathWriter.Difference,
            FormulaOperator.Multiply => FormulaMathWriter.Times,
            _ => RaisedOver,
        },
        FormulaAtomKind.Operator);

    // A part already calculated is drawn as its value (FormulaNotation.ResultOf).
    private FormulaLayout Node(FormulaNode node, bool raised, bool inside)
    {
        FormulaValueText? result = _notation.ResultOf(node);
        return result is null ? Part(node, raised, inside) : Value(result, inside);
    }

    private FormulaLayout Part(FormulaNode node, bool raised, bool inside) => node switch
    {
        FormulaNumber number => Number(number),
        FormulaName name => Name(name, inside),
        FormulaGroup group => new FormulaFence("(", Node(group.Inner, raised, inside: false), ")"),
        FormulaNegation negation => Row(Atom(FormulaMathWriter.Minus, FormulaAtomKind.Operator), Node(negation.Operand, raised, inside: true)),
        FormulaBinary binary => Binary(binary, raised),
        _ => Call((FormulaCall)node, raised, inside),
    };

    private FormulaLayout Number(FormulaNumber number)
    {
        FormulaAtom digits = Atom(_notation.Number(number), FormulaAtomKind.Number);
        if (!number.Exponent.HasValue)
        {
            return digits;
        }

        int exponent = number.Exponent.Value;
        FormulaAtom magnitude = Atom(FormulaMathWriter.Magnitude(exponent), FormulaAtomKind.Number);
        FormulaPower powerOfTen = new(
            Atom(FormulaMathWriter.TenTo, FormulaAtomKind.Number),
            exponent < 0 ? Row(Atom(FormulaMathWriter.Minus, FormulaAtomKind.Operator), magnitude) : magnitude);
        return number.Significand == "1" ? powerOfTen : Row(digits, Atom(FormulaMathWriter.Times, FormulaAtomKind.Operator), powerOfTen);
    }

    private FormulaLayout Name(FormulaName name, bool inside)
    {
        FormulaValueText? value = _notation.ValueOf(name);
        return value is null ? Atom(_notation.Symbol(name), FormulaAtomKind.Symbol) : Value(value, inside);
    }

    private FormulaLayout Binary(FormulaBinary binary, bool raised)
    {
        if (binary.Operator == FormulaOperator.Power)
        {
            return new FormulaPower(
                Node(binary.Left, raised, inside: true),
                Node(FormulaMathWriter.Unwrapped(binary.Right), raised: true, inside: false));
        }

        // A quotient is a fraction, whose bar groups the numerator and the denominator; raised, it stays on one line.
        if (binary.Operator == FormulaOperator.Divide && !raised)
        {
            return new FormulaFraction(
                Node(FormulaMathWriter.Unwrapped(binary.Left), raised, inside: false),
                Node(FormulaMathWriter.Unwrapped(binary.Right), raised, inside: false));
        }

        return Row(Node(binary.Left, raised, inside: true), Sign(binary.Operator), Node(binary.Right, raised, inside: true));
    }

    private FormulaLayout Call(FormulaCall call, bool raised, bool inside)
    {
        FormulaNode first = call.Arguments[0];
        switch (call.Function.Name)
        {
            case "abs":
                return new FormulaFence("|", Node(FormulaMathWriter.Unwrapped(first), raised, inside: false), "|");
            case "sqrt":
                return new FormulaRoot(Node(FormulaMathWriter.Unwrapped(first), raised, inside: false));
            case "sum":
                return Sum((FormulaName)first);
            case "table":
                return TableRow((FormulaName)first, (FormulaName)call.Arguments[1], inside);
            default:
                List<FormulaLayout> arguments = [];
                foreach (FormulaNode argument in call.Arguments)
                {
                    if (arguments.Count > 0)
                    {
                        arguments.Add(Atom(_notation.ArgumentSeparator, FormulaAtomKind.Separator));
                    }

                    arguments.Add(Node(argument, raised, inside: false));
                }

                return Row(Atom(call.Function.Name, FormulaAtomKind.Word), new FormulaFence("(", Row([.. arguments]), ")"));
        }
    }

    private FormulaLayout Sum(FormulaName list)
    {
        IReadOnlyList<FormulaValueText>? values = _notation.ValuesOf(list);
        if (values is null)
        {
            return Row(Atom(FormulaMathWriter.Sigma, FormulaAtomKind.Operator), Atom(_notation.Symbol(list), FormulaAtomKind.Symbol));
        }

        if (values.Count == 0)
        {
            return Atom(_notation.Number(FormulaNumber.Zero(list.Span)), FormulaAtomKind.Number);
        }

        List<FormulaLayout> terms = [];
        foreach (FormulaValueText value in values)
        {
            if (terms.Count > 0)
            {
                terms.Add(Atom(FormulaMathWriter.Plus, FormulaAtomKind.Operator));
            }

            terms.Add(Value(value, inside: true));
        }

        return new FormulaFence("(", Row([.. terms]), ")");
    }

    private FormulaLayout TableRow(FormulaName table, FormulaName key, bool inside)
    {
        FormulaValueText? value = _notation.RowOf(table, key);
        return value is null ? Atom(_notation.Table(table, key), FormulaAtomKind.Symbol) : Value(value, inside);
    }
}
