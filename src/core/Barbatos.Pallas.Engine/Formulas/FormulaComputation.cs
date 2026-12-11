// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Globalization;
using Barbatos.Pallas.Expressions;
using Barbatos.Pallas.Numerics;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// One evaluation of a formula for <see cref="FormulaEvaluator"/>: the tree walked once, each operation by
/// <see cref="ValueMath"/> and <see cref="Operations"/>, as the engine evaluates a line.
/// </summary>
/// <remarks>
/// The engine reports a failed operation as a Math ERROR; a formula says which of its errors it is, from the operation
/// and its operands, because a calculation sheet tells a division by zero from a root of a negative number.
/// </remarks>
internal sealed class FormulaComputation
{
    // A power of ten beyond this many places is read through double, rather than as digits moved that far.
    private const int LargestShift = 400;

    private static readonly EngineCatalog Catalog = new(SyntaxVocabulary.Standard, [], [], [], atomicWeights: null);

    private static readonly CalculatorSettings Radians = CalculatorSettings.Initial with { AngleUnit = AngleUnit.Radian };

    private readonly FormulaBindings _bindings;
    private readonly EvaluationContext _context;

    public FormulaComputation(FormulaBindings bindings)
    {
        _bindings = bindings;
        _context = new EvaluationContext(Catalog, CalculatorApp.Calculate, Radians, CalculatorProfile.Extended, EngineBudget.Default, Random.Shared, CancellationToken.None);
    }

    public FormulaResult Evaluate(FormulaNode node) => node switch
    {
        FormulaNumber number => Number(number),
        FormulaName name => Name(name),
        FormulaGroup group => Evaluate(group.Inner),
        FormulaNegation negation => Negation(negation),
        FormulaBinary binary => Binary(binary),
        _ => Call((FormulaCall)node),
    };

    /// <summary>The significand with its point moved by the power of ten: 2.5 and −3 give 0.0025, 1 and 6 give 1000000.</summary>
    internal static string Shifted(string significand, int exponent)
    {
        int point = significand.IndexOf('.', StringComparison.Ordinal);
        string digits = point < 0 ? significand : significand.Remove(point, 1);
        int whole = (point < 0 ? significand.Length : point) + exponent;
        if (whole <= 0)
        {
            return "0." + new string('0', -whole) + digits;
        }

        return whole >= digits.Length ? digits + new string('0', whole - digits.Length) : digits[..whole] + "." + digits[whole..];
    }

    // A written number is read as the line reads a literal (docs/PRECISION.md §3): exactly into decimal, and through
    // double below 10⁻¹⁴, beyond decimal, or beyond 28 significant digits.
    private static FormulaResult Number(FormulaNumber number)
    {
        int exponent = number.Exponent ?? 0;
        bool read = Math.Abs((long)exponent) <= LargestShift
            ? Binder.TryParseNumber(Shifted(number.Significand, exponent), out Value value)
            : TryParseDouble(number.Text, out value);
        return read ? FormulaResult.Success(value) : FormulaResult.Failure(FormulaErrorKind.OutOfRange, number.Span);
    }

    private static bool TryParseDouble(string text, out Value value)
    {
        double approximation = double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        bool finite = double.IsFinite(approximation);
        value = finite ? Value.FromDouble(approximation) : default;
        return finite;
    }

    // A function that fails on an argument within its domain fails for the range of its result: exp(1000). The domains
    // are those of the double each function is computed on.
    private static FormulaErrorKind FunctionError(string function, Value argument)
    {
        double x = argument.ToDouble();
        bool inDomain = function switch
        {
            "sqrt" => x >= 0d,
            "ln" or "log" => x > 0d,
            "asin" or "acos" => Math.Abs(x) <= 1d,
            "tan" => false,
            _ => true,
        };

        return inDomain ? FormulaErrorKind.OutOfRange : FormulaErrorKind.OutOfDomain;
    }

    /// <summary>Whether a real value is below zero.</summary>
    internal static bool IsNegative(Value value) => value.Kind == ValueKind.DecimalReal ? value.ToDecimal() < 0m : value.ToDouble() < 0d;

    private static bool IsInteger(Value value) => value.Kind == ValueKind.DecimalReal ? decimal.IsInteger(value.ToDecimal()) : double.IsInteger(value.ToDouble());

    private static Value Extreme(Value[] values, int order)
    {
        // The first of equal values is kept, so min(a, b) is a exactly when a and b are equal.
        Value extreme = values[0];
        for (int index = 1; index < values.Length; index++)
        {
            if (RealOrder.Instance.Compare(values[index], extreme) * order > 0)
            {
                extreme = values[index];
            }
        }

        return extreme;
    }

    private static FormulaResult Unbound(FormulaName name) => FormulaResult.Failure(FormulaErrorKind.UnboundName, name.Span, name.Name);

    private FormulaResult Name(FormulaName name) =>
        _bindings.TryGetNumber(name.Name, out Value value) ? FormulaResult.Success(value) : Unbound(name);

    private FormulaResult Negation(FormulaNegation negation)
    {
        FormulaResult operand = Evaluate(negation.Operand);
        if (!operand.Succeeded)
        {
            return operand;
        }

        // The negation of a real number is always one.
        return FormulaResult.Success(ValueMath.Negate(operand.Value, _context).Value);
    }

    private FormulaResult Binary(FormulaBinary binary)
    {
        FormulaResult left = Evaluate(binary.Left);
        if (!left.Succeeded)
        {
            return left;
        }

        FormulaResult right = Evaluate(binary.Right);
        if (!right.Succeeded)
        {
            return right;
        }

        Value a = left.Value;
        Value b = right.Value;
        if (binary.Operator == FormulaOperator.Power)
        {
            return Power(a, b, binary.OperatorSpan);
        }

        if (binary.Operator == FormulaOperator.Divide && b.IsZero)
        {
            return FormulaResult.Failure(FormulaErrorKind.DivisionByZero, binary.OperatorSpan);
        }

        EvalResult result = binary.Operator switch
        {
            FormulaOperator.Add => ValueMath.Add(a, b, _context),
            FormulaOperator.Subtract => ValueMath.Subtract(a, b, _context),
            FormulaOperator.Multiply => ValueMath.Multiply(a, b, _context),
            _ => ValueMath.Divide(a, b, _context),
        };

        return result.Succeeded
            ? FormulaResult.Success(result.Value)
            : FormulaResult.Failure(FormulaErrorKind.OutOfRange, binary.OperatorSpan);
    }

    // Two rules differ from the line's (docs/FORMULAS.md §4). x⁰ is 1 for every x, 0⁰ included, as in IEEE 754 and every
    // programming language, so that a coefficient (h/h0)^n with n = 0 is 1; on the calculator 0⁰ is a Math ERROR (p. 171).
    // And a negative number has a real power only for a whole exponent: the calculator takes the real root for an
    // exponent that is a fraction of odd denominator, (−8)^(1/3) = −2, but an exponent computed from inputs, 2/α, is
    // such a fraction or not by the last digit of α (2/63.3 = 20/633, 2/63.2 = 5/158), and a formula's outcome must not
    // turn on that.
    private FormulaResult Power(Value power, Value exponent, SourceSpan span)
    {
        if (power.IsZero && exponent.IsZero)
        {
            return FormulaResult.Success(Value.One);
        }

        if (IsNegative(power) && !IsInteger(exponent))
        {
            return FormulaResult.Failure(FormulaErrorKind.OutOfDomain, span);
        }

        EvalResult result = ValueMath.Power(power, exponent, _context);
        if (result.Succeeded)
        {
            return FormulaResult.Success(result.Value);
        }

        // 0 to a negative power is 1/0; any other power that fails is beyond the range of double.
        return FormulaResult.Failure(power.IsZero ? FormulaErrorKind.DivisionByZero : FormulaErrorKind.OutOfRange, span);
    }

    private FormulaResult Call(FormulaCall call)
    {
        string function = call.Function.Name;
        if (function == "sum")
        {
            return Sum(call);
        }

        if (function == "table")
        {
            return Table(call);
        }

        Value[] arguments = new Value[call.Arguments.Length];
        for (int index = 0; index < arguments.Length; index++)
        {
            FormulaResult argument = Evaluate(call.Arguments[index]);
            if (!argument.Succeeded)
            {
                return argument;
            }

            arguments[index] = argument.Value;
        }

        Value x = arguments[0];
        EvalResult result = function switch
        {
            "abs" => Operations.Evaluate(Operation.Absolute, [x], _context),
            "sqrt" => ValueMath.SquareRoot(x, _context),
            "min" => Extreme(arguments, order: -1),
            "max" => Extreme(arguments, order: 1),
            "floor" => Operations.Evaluate(Operation.LargestInteger, [x], _context),
            "ceil" => Ceiling(x),
            "exp" => Operations.Evaluate(Operation.Exp, [x], _context),
            "ln" => Operations.Evaluate(Operation.Ln, [x], _context),
            "log" => Operations.Evaluate(Operation.Log10, [x], _context),
            "sin" => Operations.Evaluate(Operation.Sin, [x], _context),
            "cos" => Operations.Evaluate(Operation.Cos, [x], _context),
            "tan" => Operations.Evaluate(Operation.Tan, [x], _context),
            "asin" => Operations.Evaluate(Operation.Asin, [x], _context),
            "acos" => Operations.Evaluate(Operation.Acos, [x], _context),
            _ => Operations.Evaluate(Operation.Atan, [x], _context),
        };

        return result.Succeeded
            ? FormulaResult.Success(result.Value)
            : FormulaResult.Failure(FunctionError(function, x), call.Span);
    }

    // The least integer not below x, as Intg gives the greatest not above it (Operations.IntegerPart).
    private EvalResult Ceiling(Value value) => value.Kind == ValueKind.DecimalReal
        ? Value.FromDecimal(Math.Ceiling(value.ToDecimal()), value.IsExact, form: null)
        : ValueMath.Real(Math.Ceiling(value.ToDouble()), null, _context);

    private FormulaResult Sum(FormulaCall call)
    {
        FormulaName list = (FormulaName)call.Arguments[0];
        if (!_bindings.TryGetList(list.Name, out ImmutableArray<Value> values))
        {
            return Unbound(list);
        }

        // Added up in order from exact zero, so a sum of decimals is exact.
        Value total = Value.Zero;
        foreach (Value value in values)
        {
            EvalResult sum = ValueMath.Add(total, value, _context);
            if (!sum.Succeeded)
            {
                return FormulaResult.Failure(FormulaErrorKind.OutOfRange, call.Span);
            }

            total = sum.Value;
        }

        return FormulaResult.Success(total);
    }

    private FormulaResult Table(FormulaCall call)
    {
        FormulaName table = (FormulaName)call.Arguments[0];
        FormulaName key = (FormulaName)call.Arguments[1];
        if (!_bindings.TryGetTable(table.Name, out FrozenDictionary<string, Value>? rows))
        {
            return Unbound(table);
        }

        if (!_bindings.TryGetKey(key.Name, out string? text))
        {
            return Unbound(key);
        }

        return rows.TryGetValue(text, out Value value)
            ? FormulaResult.Success(value)
            : FormulaResult.Failure(FormulaErrorKind.MissingRow, call.Span, table.Name);
    }
}
