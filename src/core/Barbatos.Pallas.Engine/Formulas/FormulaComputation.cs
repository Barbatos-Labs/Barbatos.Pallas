// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Globalization;
using System.Runtime.CompilerServices;
using Barbatos.Pallas.Expressions;
using Barbatos.Pallas.Numerics;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// One evaluation of a formula for <see cref="FormulaEvaluator"/>: the tree walked once, each operation by
/// <see cref="ValueMath"/> and <see cref="Operations"/>, as the engine evaluates a line.
/// </summary>
/// <remarks>
/// <para>
/// The engine reports a failed operation as a Math ERROR; a formula says which of its errors it is, from the operation
/// and its operands, because a calculation sheet tells a division by zero from a root of a negative number.
/// </para>
/// <para>
/// A traced computation also keeps each operation it calculated, with its value and its stage (<see cref="FormulaStep"/>):
/// the stages of the operands are known when the operation is kept, since an operation is calculated after them.
/// </para>
/// <para>
/// An evaluation allocates nothing once the written numbers of its formula have been read, but where it looks for an
/// exact form, as the line does: the context is shared, a written number is read the first time it is calculated and
/// kept with its tree, and the computation is a value on the stack. Measured on 11 Dec 2026, a context and its stopwatch
/// per evaluation and a number read from its text each time cost 208 to 840 bytes and up to half the time of an
/// evaluation: <c>max(H/500, c/20, 15)</c> went from 665 to 313 ns. What remains is the arithmetic and the lookup of
/// each name, which a compiled form of the formula would not save, since names are bound for each calculation; and, for
/// the square root of an exact decimal, the search for its exact form that the line makes too (about 2 µs).
/// </para>
/// </remarks>
internal readonly struct FormulaComputation
{
    // A power of ten beyond this many places is read through double, rather than as digits moved that far.
    private const int LargestShift = 400;

    private static readonly EngineCatalog Catalog = new(SyntaxVocabulary.Standard, [], [], [], atomicWeights: null);

    private static readonly CalculatorSettings Radians = CalculatorSettings.Initial with { AngleUnit = AngleUnit.Radian };

    // One context serves every evaluation, on every thread: what a formula calculates only reads it - its profile, its
    // settings, its application - and nothing a formula calculates iterates or integrates, which is what writes it.
    private static readonly EvaluationContext Context = new(Catalog, CalculatorApp.Calculate, Radians, CalculatorProfile.Extended, EngineBudget.Default, Random.Shared, CancellationToken.None);

    // A written number is read once, the first time it is calculated, and its value is kept for as long as its tree is.
    private static readonly ConditionalWeakTable<FormulaNumber, StrongBox<Value>> Numbers = [];

    private readonly FormulaBindings _bindings;
    private readonly StepRecord? _record;

    public FormulaComputation(FormulaBindings bindings, bool traced = false)
    {
        _bindings = bindings;
        _record = traced ? new StepRecord() : null;
    }

    /// <summary>The operations calculated so far, in order; none when the computation is not traced.</summary>
    public ImmutableArray<FormulaStep> Steps => _record?.Steps.ToImmutable() ?? [];

    public FormulaResult Evaluate(FormulaNode node)
    {
        FormulaResult result = node switch
        {
            FormulaNumber number => Number(number),
            FormulaName name => Name(name),
            FormulaGroup group => Evaluate(group.Inner),
            FormulaNegation negation => Negation(negation),
            FormulaBinary binary => Binary(binary),
            _ => Call((FormulaCall)node),
        };

        if (_record is not null && result.Succeeded)
        {
            _record.Keep(node, result.Value);
        }

        return result;
    }

    /// <summary>What parentheses hold, however many: a group is written, and calculated, as what it holds.</summary>
    internal static FormulaNode Unwrapped(FormulaNode node) => node switch
    {
        FormulaGroup group => Unwrapped(group.Inner),
        _ => node,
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
        if (Numbers.TryGetValue(number, out StrongBox<Value>? known))
        {
            return FormulaResult.Success(known.Value);
        }

        int exponent = number.Exponent ?? 0;
        bool read = Math.Abs((long)exponent) <= LargestShift
            ? Binder.TryParseNumber(Shifted(number.Significand, exponent), out Value value)
            : TryParseDouble(number.Text, out value);
        if (!read)
        {
            return FormulaResult.Failure(FormulaErrorKind.OutOfRange, number, number.Span);
        }

        Numbers.AddOrUpdate(number, new StrongBox<Value>(value));
        return FormulaResult.Success(value);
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

    private static FormulaResult Unbound(FormulaName name) => FormulaResult.Failure(FormulaErrorKind.UnboundName, name, name.Span, name.Name);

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
        return FormulaResult.Success(ValueMath.Negate(operand.Value, Context).Value);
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
            return Power(a, b, binary);
        }

        if (binary.Operator == FormulaOperator.Divide && b.IsZero)
        {
            return FormulaResult.Failure(FormulaErrorKind.DivisionByZero, binary, binary.OperatorSpan);
        }

        EvalResult result = binary.Operator switch
        {
            FormulaOperator.Add => ValueMath.Add(a, b, Context),
            FormulaOperator.Subtract => ValueMath.Subtract(a, b, Context),
            FormulaOperator.Multiply => ValueMath.Multiply(a, b, Context),
            _ => ValueMath.Divide(a, b, Context),
        };

        return result.Succeeded
            ? FormulaResult.Success(result.Value)
            : FormulaResult.Failure(FormulaErrorKind.OutOfRange, binary, binary.OperatorSpan);
    }

    // Two rules differ from the line's (docs/FORMULAS.md §4). x⁰ is 1 for every x, 0⁰ included, as in IEEE 754 and every
    // programming language, so that a coefficient (h/h0)^n with n = 0 is 1; on the calculator 0⁰ is a Math ERROR (p. 171).
    // And a negative number has a real power only for a whole exponent: the calculator takes the real root for an
    // exponent that is a fraction of odd denominator, (−8)^(1/3) = −2, but an exponent computed from inputs, 2/α, is
    // such a fraction or not by the last digit of α (2/63.3 = 20/633, 2/63.2 = 5/158), and a formula's outcome must not
    // turn on that.
    private static FormulaResult Power(Value power, Value exponent, FormulaBinary binary)
    {
        if (power.IsZero && exponent.IsZero)
        {
            return FormulaResult.Success(Value.One);
        }

        if (IsNegative(power) && !IsInteger(exponent))
        {
            return FormulaResult.Failure(FormulaErrorKind.OutOfDomain, binary, binary.OperatorSpan);
        }

        EvalResult result = ValueMath.Power(power, exponent, Context);
        if (result.Succeeded)
        {
            return FormulaResult.Success(result.Value);
        }

        // 0 to a negative power is 1/0; any other power that fails is beyond the range of double.
        return FormulaResult.Failure(power.IsZero ? FormulaErrorKind.DivisionByZero : FormulaErrorKind.OutOfRange, binary, binary.OperatorSpan);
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

        FormulaResult first = Evaluate(call.Arguments[0]);
        if (!first.Succeeded)
        {
            return first;
        }

        if (function is "min" or "max")
        {
            return Extreme(call, first.Value, function == "max" ? 1 : -1);
        }

        Value x = first.Value;
        EvalResult result = function switch
        {
            "abs" => Operations.Evaluate(Operation.Absolute, [x], Context),
            "sqrt" => ValueMath.SquareRoot(x, Context),
            "floor" => Operations.Evaluate(Operation.LargestInteger, [x], Context),
            "ceil" => Ceiling(x),
            "exp" => Operations.Evaluate(Operation.Exp, [x], Context),
            "ln" => Operations.Evaluate(Operation.Ln, [x], Context),
            "log" => Operations.Evaluate(Operation.Log10, [x], Context),
            "sin" => Operations.Evaluate(Operation.Sin, [x], Context),
            "cos" => Operations.Evaluate(Operation.Cos, [x], Context),
            "tan" => Operations.Evaluate(Operation.Tan, [x], Context),
            "asin" => Operations.Evaluate(Operation.Asin, [x], Context),
            "acos" => Operations.Evaluate(Operation.Acos, [x], Context),
            _ => Operations.Evaluate(Operation.Atan, [x], Context),
        };

        return result.Succeeded
            ? FormulaResult.Success(result.Value)
            : FormulaResult.Failure(FunctionError(function, x), call, call.Span);
    }

    // The arguments after the first, from left to right; the first of equal values is kept, so min(a, b) is a exactly
    // when a and b are equal.
    private FormulaResult Extreme(FormulaCall call, Value first, int order)
    {
        Value extreme = first;
        for (int index = 1; index < call.Arguments.Length; index++)
        {
            FormulaResult argument = Evaluate(call.Arguments[index]);
            if (!argument.Succeeded)
            {
                return argument;
            }

            if (RealOrder.Instance.Compare(argument.Value, extreme) * order > 0)
            {
                extreme = argument.Value;
            }
        }

        return FormulaResult.Success(extreme);
    }

    // The least integer not below x, as Intg gives the greatest not above it (Operations.IntegerPart).
    private static EvalResult Ceiling(Value value) => value.Kind == ValueKind.DecimalReal
        ? Value.FromDecimal(Math.Ceiling(value.ToDecimal()), value.IsExact, form: null)
        : ValueMath.Real(Math.Ceiling(value.ToDouble()), null, Context);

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
            EvalResult sum = ValueMath.Add(total, value, Context);
            if (!sum.Succeeded)
            {
                return FormulaResult.Failure(FormulaErrorKind.OutOfRange, call, call.Span);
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
            : FormulaResult.Failure(FormulaErrorKind.MissingRow, call, call.Span, table.Name);
    }

    /// <summary>The operations of a traced computation, each kept with its stage once it is calculated.</summary>
    private sealed class StepRecord
    {
        private readonly Dictionary<FormulaNode, int> _stages = [];

        public ImmutableArray<FormulaStep>.Builder Steps { get; } = ImmutableArray.CreateBuilder<FormulaStep>();

        // An operation is at one stage more than its latest operand, and a sign at the stage of what it signs, so that
        // the sign of a value is no step. A value - a number, a name, a row of a table - is at stage 0; a group is what
        // it holds.
        public void Keep(FormulaNode node, Value value)
        {
            int stage = node switch
            {
                FormulaBinary binary => 1 + Math.Max(StageOf(binary.Left), StageOf(binary.Right)),
                FormulaNegation negation => StageOf(negation.Operand),
                FormulaCall call => call.Function.Name == "table" ? 0 : 1 + call.Arguments.Max(StageOf),
                _ => 0,
            };

            if (stage > 0)
            {
                _stages[node] = stage;
                Steps.Add(new FormulaStep(node, value, stage));
            }
        }

        private int StageOf(FormulaNode operand) => _stages.GetValueOrDefault(Unwrapped(operand));
    }
}
