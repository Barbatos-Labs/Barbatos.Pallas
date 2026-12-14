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
/// line; and whether it stands next to an operator, where a negative value is fenced, as in the text. Each box is given
/// the node it draws (<see cref="FormulaLayout.Node"/>).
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

    // Rows are merged, so that a row never holds another, and a row of one piece is that piece. A row merged into another
    // leaves no box of its own; its pieces keep their nodes.
    private static FormulaLayout Row(FormulaNode node, params ReadOnlySpan<FormulaLayout> items)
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

        return flat.Count == 1 ? flat[0] : new FormulaRow(flat.ToImmutable(), node);
    }

    private static FormulaLayout Value(FormulaValueText value, bool inside, FormulaNode node)
    {
        FormulaAtom atom = new(value.Text, FormulaAtomKind.Value, node);
        return inside && value.IsNegative ? new FormulaFence("(", atom, ")", node) : atom;
    }

    private static FormulaAtom Sign(FormulaBinary binary) => new(
        binary.Operator switch
        {
            FormulaOperator.Add => FormulaMathWriter.Plus,
            FormulaOperator.Subtract => FormulaMathWriter.Difference,
            FormulaOperator.Multiply => FormulaMathWriter.Times,
            _ => RaisedOver,
        },
        FormulaAtomKind.Operator,
        binary);

    // A part already calculated is drawn as its value (FormulaNotation.ResultOf).
    private FormulaLayout Node(FormulaNode node, bool raised, bool inside)
    {
        FormulaValueText? result = _notation.ResultOf(node);
        return result is null ? Part(node, raised, inside) : Value(result, inside, node);
    }

    private FormulaLayout Part(FormulaNode node, bool raised, bool inside) => node switch
    {
        FormulaNumber number => Number(number),
        FormulaName name => Name(name, inside),
        FormulaGroup group => new FormulaFence("(", Node(group.Inner, raised, inside: false), ")", group),
        FormulaNegation negation => Row(
            negation,
            new FormulaAtom(FormulaMathWriter.Minus, FormulaAtomKind.Operator, negation),
            Node(negation.Operand, raised, inside: true)),
        FormulaBinary binary => Binary(binary, raised),
        _ => Call((FormulaCall)node, raised, inside),
    };

    private FormulaLayout Number(FormulaNumber number)
    {
        FormulaAtom digits = new(_notation.Number(number), FormulaAtomKind.Number, number);
        if (!number.Exponent.HasValue)
        {
            return digits;
        }

        int exponent = number.Exponent.Value;
        FormulaAtom magnitude = new(FormulaMathWriter.Magnitude(exponent), FormulaAtomKind.Number, number);
        FormulaPower powerOfTen = new(
            new FormulaAtom(FormulaMathWriter.TenTo, FormulaAtomKind.Number, number),
            exponent < 0 ? Row(number, new FormulaAtom(FormulaMathWriter.Minus, FormulaAtomKind.Operator, number), magnitude) : magnitude,
            number);
        return number.Significand == "1"
            ? powerOfTen
            : Row(number, digits, new FormulaAtom(FormulaMathWriter.Times, FormulaAtomKind.Operator, number), powerOfTen);
    }

    private FormulaLayout Name(FormulaName name, bool inside)
    {
        FormulaValueText? value = _notation.ValueOf(name);
        return value is null ? Symbol(name) : Value(value, inside, name);
    }

    // The symbol of a name in the runs the notation draws it in, each an atom; a run with no text is no run, and a name
    // with no run is drawn as its symbol (FormulaNotation.DrawnSymbol).
    private FormulaLayout Symbol(FormulaName name)
    {
        IReadOnlyList<FormulaSymbolPart> parts = _notation.DrawnSymbol(name) ?? [];
        List<FormulaLayout> runs = [];
        foreach (FormulaSymbolPart part in parts)
        {
            if (!string.IsNullOrEmpty(part.Text))
            {
                runs.Add(new FormulaAtom(part.Text, part.IsSubscript ? FormulaAtomKind.Subscript : FormulaAtomKind.Symbol, name));
            }
        }

        return runs.Count == 0 ? new FormulaAtom(_notation.Symbol(name), FormulaAtomKind.Symbol, name) : Row(name, [.. runs]);
    }

    private FormulaLayout Binary(FormulaBinary binary, bool raised)
    {
        if (binary.Operator == FormulaOperator.Power)
        {
            return new FormulaPower(
                Node(binary.Left, raised, inside: true),
                Node(FormulaMathWriter.Unwrapped(binary.Right), raised: true, inside: false),
                binary);
        }

        // A quotient is a fraction, whose bar groups the numerator and the denominator; raised, it stays on one line.
        if (binary.Operator == FormulaOperator.Divide && !raised)
        {
            return new FormulaFraction(
                Node(FormulaMathWriter.Unwrapped(binary.Left), raised, inside: false),
                Node(FormulaMathWriter.Unwrapped(binary.Right), raised, inside: false),
                binary);
        }

        return Row(binary, Node(binary.Left, raised, inside: true), Sign(binary), Node(binary.Right, raised, inside: true));
    }

    private FormulaLayout Call(FormulaCall call, bool raised, bool inside)
    {
        FormulaNode first = call.Arguments[0];
        switch (call.Function.Name)
        {
            case "abs":
                return new FormulaFence("|", Node(FormulaMathWriter.Unwrapped(first), raised, inside: false), "|", call);
            case "sqrt":
                return new FormulaRoot(Node(FormulaMathWriter.Unwrapped(first), raised, inside: false), call);
            case "sum":
                return Sum(call, (FormulaName)first);
            case "table":
                return TableRow(call, inside);
            default:
                List<FormulaLayout> arguments = [];
                foreach (FormulaNode argument in call.Arguments)
                {
                    if (arguments.Count > 0)
                    {
                        arguments.Add(new FormulaAtom(_notation.ArgumentSeparator, FormulaAtomKind.Separator, call));
                    }

                    arguments.Add(Node(argument, raised, inside: false));
                }

                return Row(
                    call,
                    new FormulaAtom(call.Function.Name, FormulaAtomKind.Word, call),
                    new FormulaFence("(", Row(call, [.. arguments]), ")", call));
        }
    }

    // Σ L, or the values of the list, each a box of the list's name, in parentheses as one value; the sum of none is 0.
    private FormulaLayout Sum(FormulaCall call, FormulaName list)
    {
        IReadOnlyList<FormulaValueText>? values = _notation.ValuesOf(list);
        if (values is null)
        {
            return Row(call, new FormulaAtom(FormulaMathWriter.Sigma, FormulaAtomKind.Operator, call), Symbol(list));
        }

        if (values.Count == 0)
        {
            return new FormulaAtom(_notation.Number(FormulaNumber.Zero(list.Span)), FormulaAtomKind.Number, call);
        }

        List<FormulaLayout> terms = [];
        foreach (FormulaValueText value in values)
        {
            if (terms.Count > 0)
            {
                terms.Add(new FormulaAtom(FormulaMathWriter.Plus, FormulaAtomKind.Operator, call));
            }

            terms.Add(Value(value, inside: true, list));
        }

        return new FormulaFence("(", Row(call, [.. terms]), ")", call);
    }

    private FormulaLayout TableRow(FormulaCall call, bool inside)
    {
        FormulaName table = (FormulaName)call.Arguments[0];
        FormulaName key = (FormulaName)call.Arguments[1];
        FormulaValueText? value = _notation.RowOf(table, key);
        return value is null ? new FormulaAtom(_notation.Table(table, key), FormulaAtomKind.Symbol, call) : Value(value, inside, call);
    }
}
