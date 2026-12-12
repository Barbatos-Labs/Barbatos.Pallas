// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Immutable;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// The calculation of a formula step by step (<see cref="FormulaEvaluator.Trace"/>): its result, and the value of every
/// operation on the way to it.
/// </summary>
/// <remarks>
/// A calculation sheet shows a long formula reduced in stages, so that a checker follows it with a pocket calculator:
/// the formula, its values, then the values of its innermost operations, then of those around them, then the result.
/// <see cref="Steps"/> are those values and <see cref="Stages"/> how many stages there are; <see cref="FormulaStepNotation"/>
/// prints the formula at any of them.
/// </remarks>
public sealed class FormulaTrace
{
    internal FormulaTrace(FormulaResult result, ImmutableArray<FormulaStep> steps)
    {
        Result = result;
        Steps = steps;
        Stages = steps.IsEmpty ? 0 : steps.Max(step => step.Stage);
    }

    /// <summary>Gets the result, the same as <see cref="FormulaEvaluator.Evaluate"/> gives.</summary>
    public FormulaResult Result { get; }

    /// <summary>
    /// Gets the operations calculated, in the order they were: operands from left to right, each operation after its
    /// operands, and so the whole formula last. When the calculation fails, those calculated before the error.
    /// </summary>
    public ImmutableArray<FormulaStep> Steps { get; }

    /// <summary>
    /// Gets the latest stage among the steps: that of the whole formula when it gave a value, and 0 when it has no
    /// operation to calculate - a number, a name, a row of a table or the sign of one.
    /// </summary>
    public int Stages { get; }
}
