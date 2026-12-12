// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using Barbatos.Pallas.Expressions;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// Evaluates a formula read by <see cref="FormulaParser"/> with the values bound to its names, under the precision rule
/// of the engine (docs/FORMULAS.md §4).
/// </summary>
/// <remarks>
/// <para>
/// A formula is calculated as the engine calculates a line, by the same arithmetic and the same functions, so a design
/// formula is as precise as the calculator: a written number is read into <see cref="decimal"/> exactly, <c>0.1+0.2</c>
/// is exactly 0.3 and <c>h0^2</c> exactly the square of the <see cref="decimal"/> bound to <c>h0</c>; a function on
/// <see cref="double"/>, such as a root or a sine, gives 15 significant digits (docs/PRECISION.md §3).
/// </para>
/// <para>
/// The range is that of the <see cref="CalculatorProfile.Extended"/> profile, the range of <see cref="double"/>, because a
/// formula serves engineering and accounting work and not the calculator's display. Angles are in radians, as in every
/// programming language, since a formula has no angle setting to depend on.
/// </para>
/// <para>
/// Two powers differ from the line, on purpose: <c>x^0</c> is 1 for every <c>x</c>, <c>0^0</c> included, as in every
/// programming language and in the polynomials a formula writes; and a negative number has a real power only for a
/// whole exponent, because an exponent calculated from data, <c>2/a</c>, is a fraction of odd denominator only by the
/// accident of its last digit (docs/FORMULAS.md §4).
/// </para>
/// <para>
/// Evaluation stops at the first error, operands from left to right, and returns it with its span; nothing throws for a
/// value. The work is bounded by the size of the formula and of the lists it adds up.
/// </para>
/// </remarks>
public static class FormulaEvaluator
{
    /// <summary>Evaluates a formula.</summary>
    /// <param name="formula">The formula: the <see cref="FormulaParseResult.Root"/> of a text that was read.</param>
    /// <param name="bindings">The values of the names the formula uses.</param>
    /// <returns>The value, or why there is none.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="formula"/> or <paramref name="bindings"/> is <see langword="null"/>.</exception>
    public static FormulaResult Evaluate(FormulaNode formula, FormulaBindings bindings)
    {
        ArgumentNullException.ThrowIfNull(formula);
        ArgumentNullException.ThrowIfNull(bindings);
        return new FormulaComputation(bindings).Evaluate(formula);
    }

    /// <summary>Evaluates a formula step by step, keeping the value of every operation on the way to its result.</summary>
    /// <param name="formula">The formula: the <see cref="FormulaParseResult.Root"/> of a text that was read.</param>
    /// <param name="bindings">The values of the names the formula uses.</param>
    /// <returns>The result, the same as <see cref="Evaluate"/> gives, and the steps that led to it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="formula"/> or <paramref name="bindings"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// The calculation is the same as <see cref="Evaluate"/>'s, operation for operation; only the values on the way are
    /// kept, for a calculation sheet to show a long formula in stages (<see cref="FormulaStepNotation"/>).
    /// </remarks>
    public static FormulaTrace Trace(FormulaNode formula, FormulaBindings bindings)
    {
        ArgumentNullException.ThrowIfNull(formula);
        ArgumentNullException.ThrowIfNull(bindings);
        FormulaComputation computation = new(bindings, traced: true);
        FormulaResult result = computation.Evaluate(formula);
        return new FormulaTrace(result, computation.Steps);
    }
}
