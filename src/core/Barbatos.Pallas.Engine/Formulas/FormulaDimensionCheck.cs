// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using Barbatos.Pallas.Expressions;
using Barbatos.Pallas.Numerics;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// One check of a formula's dimension for <see cref="FormulaDimensions"/>: the tree walked once, in the order evaluation
/// walks it, the first error kept.
/// </summary>
internal sealed class FormulaDimensionCheck
{
    // A fraction of denominator up to 16 is a whole number of 720720ths, as QuantityDimension holds its exponents.
    private const long LargestDenominator = 16;

    private readonly Func<string, QuantityDimension?> _dimensionOf;

    public FormulaDimensionCheck(Func<string, QuantityDimension?> dimensionOf) => _dimensionOf = dimensionOf;

    /// <summary>Gets the first error, once <see cref="Walk"/> has returned <see langword="null"/>.</summary>
    public FormulaDimensionError Error { get; private set; }

    /// <summary>The dimension of a part of a formula, and whether the part is written in numbers alone.</summary>
    /// <param name="Dimension">The dimension.</param>
    /// <param name="Literal">Whether the part is written in numbers alone, with no name: its dimension is then that of a pure number.</param>
    internal readonly record struct Part(QuantityDimension Dimension, bool Literal);

    /// <summary>The dimension of a part of a formula, or <see langword="null"/> and <see cref="Error"/> set.</summary>
    public Part? Walk(FormulaNode node) => node switch
    {
        FormulaNumber => new Part(QuantityDimension.None, Literal: true),
        FormulaName name => Named(name),
        FormulaGroup group => Walk(group.Inner),
        FormulaNegation negation => Walk(negation.Operand),
        FormulaBinary binary => Binary(binary),
        _ => Call((FormulaCall)node),
    };

    // An exponent written in numbers alone, evaluated without bindings and read as a fraction. An exact decimal is off by
    // its 28th digit, as 1/3 is; an approximate one holds 15 significant digits (ValueMath).
    private static (long Numerator, long Denominator)? Fraction(FormulaNode exponent)
    {
        FormulaResult result = FormulaEvaluator.Evaluate(exponent, new FormulaBindings());
        if (!result.Succeeded || result.Value.Kind != ValueKind.DecimalReal)
        {
            return null;
        }

        decimal value = result.Value.ToDecimal();
        decimal tolerance = result.Value.IsExact
            ? 0.0000000000000000000000001m * Math.Max(1m, Math.Abs(value))
            : ValueMath.RelativeTolerance * Math.Abs(value);
        return Fractions.TryFromDecimal(value, LargestDenominator, tolerance, out long numerator, out long denominator)
            ? (numerator, denominator)
            : null;
    }

    private Part? Fail(FormulaDimensionErrorKind kind, FormulaNode node, QuantityDimension found, QuantityDimension expected, string? name = null) =>
        Fail(kind, node, node.Span, found, expected, name);

    private Part? Fail(FormulaDimensionErrorKind kind, FormulaNode node, SourceSpan span, QuantityDimension found, QuantityDimension expected, string? name = null)
    {
        Error = new FormulaDimensionError(kind, node, span, found, expected, name);
        return null;
    }

    private Part? Named(FormulaName name)
    {
        QuantityDimension? dimension = _dimensionOf(name.Name);
        return dimension is null
            ? Fail(FormulaDimensionErrorKind.UnknownDimension, name, QuantityDimension.None, QuantityDimension.None, name.Name)
            : new Part(dimension.Value, Literal: false);
    }

    private Part? Binary(FormulaBinary binary)
    {
        Part? left = Walk(binary.Left);
        if (left is null)
        {
            return null;
        }

        Part? right = Walk(binary.Right);
        if (right is null)
        {
            return null;
        }

        return binary.Operator switch
        {
            FormulaOperator.Add or FormulaOperator.Subtract => Like(left.Value, right.Value, binary.Right),
            FormulaOperator.Power => Power(left.Value, right.Value, binary.Right),
            _ => Product(left.Value, right.Value, binary),
        };
    }

    // A part written in numbers alone is in the unit of the quantity beside it: h - 30, max(0, N).
    private Part? Like(Part before, Part term, FormulaNode node)
    {
        if (term.Literal)
        {
            return before;
        }

        return before.Literal || before.Dimension == term.Dimension
            ? term
            : Fail(FormulaDimensionErrorKind.Unlike, node, term.Dimension, before.Dimension);
    }

    private Part? Product(Part left, Part right, FormulaBinary binary)
    {
        QuantityDimension? dimension = binary.Operator == FormulaOperator.Multiply
            ? left.Dimension.Product(right.Dimension)
            : left.Dimension.Quotient(right.Dimension);
        return dimension is null
            ? Fail(FormulaDimensionErrorKind.IrregularExponent, binary, binary.OperatorSpan, QuantityDimension.None, QuantityDimension.None)
            : new Part(dimension.Value, left.Literal && right.Literal);
    }

    private Part? Power(Part power, Part exponent, FormulaNode node)
    {
        if (!exponent.Dimension.IsNone)
        {
            return Fail(FormulaDimensionErrorKind.NotDimensionless, node, exponent.Dimension, QuantityDimension.None);
        }

        if (power.Dimension.IsNone)
        {
            return new Part(QuantityDimension.None, power.Literal && exponent.Literal);
        }

        if (!exponent.Literal)
        {
            return Fail(FormulaDimensionErrorKind.VariableExponent, node, power.Dimension, QuantityDimension.None);
        }

        (long Numerator, long Denominator)? fraction = Fraction(node);
        QuantityDimension? raised = fraction is null ? null : power.Dimension.Power(fraction.Value.Numerator, fraction.Value.Denominator);
        return raised is null
            ? Fail(FormulaDimensionErrorKind.IrregularExponent, node, power.Dimension, QuantityDimension.None)
            : new Part(raised.Value, Literal: false);
    }

    private Part? Call(FormulaCall call)
    {
        string function = call.Function.Name;
        if (function is "sum" or "table")
        {
            // The dimension of the numbers of the list, or of the table; the key, which picks a row, has none.
            return Named((FormulaName)call.Arguments[0]);
        }

        Part[] arguments = new Part[call.Arguments.Length];
        for (int index = 0; index < arguments.Length; index++)
        {
            Part? argument = Walk(call.Arguments[index]);
            if (argument is null)
            {
                return null;
            }

            arguments[index] = argument.Value;
        }

        Part x = arguments[0];
        FormulaNode node = call.Arguments[0];
        return function switch
        {
            "abs" or "floor" or "ceil" => x,
            "sqrt" => Root(x, node),
            "min" or "max" => Extreme(arguments, call),
            _ => x.Dimension.IsNone ? x : Fail(FormulaDimensionErrorKind.NotDimensionless, node, x.Dimension, QuantityDimension.None),
        };
    }

    private Part? Root(Part x, FormulaNode node)
    {
        QuantityDimension? root = x.Dimension.Power(1, 2);
        return root is null
            ? Fail(FormulaDimensionErrorKind.IrregularExponent, node, x.Dimension, QuantityDimension.None)
            : new Part(root.Value, x.Literal);
    }

    private Part? Extreme(Part[] arguments, FormulaCall call)
    {
        Part extreme = arguments[0];
        for (int index = 1; index < arguments.Length; index++)
        {
            Part? like = Like(extreme, arguments[index], call.Arguments[index]);
            if (like is null)
            {
                return null;
            }

            extreme = like.Value;
        }

        return extreme;
    }
}
