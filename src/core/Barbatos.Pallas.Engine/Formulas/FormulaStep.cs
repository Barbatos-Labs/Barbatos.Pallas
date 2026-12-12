// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using Barbatos.Pallas.Expressions;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// One step of the calculation of a formula: an operation and the value it gave (<see cref="FormulaEvaluator.Trace"/>).
/// </summary>
/// <remarks>
/// <para>
/// A step is an operation the calculation does: an arithmetic operation, a function - <c>sum</c> included, which adds a
/// list up -, or the sign of something calculated, <c>−(a + b)</c>. What is written as a value is not a step: a number,
/// a name, a row of a table, which is looked up as a name is, and the sign of one of them, <c>−5</c> or <c>−M</c>.
/// </para>
/// <para>
/// <see cref="Stage"/> orders the steps as a calculation sheet reduces a formula, the innermost first: in
/// <c>1 - sqrt(1 - 2*am)</c>, <c>2*am</c> is at stage 1, <c>1 - 2*am</c> at stage 2, the root at stage 3 and the whole
/// formula at stage 4. <see cref="FormulaStepNotation"/> writes the steps of the stages it is given as their values.
/// </para>
/// </remarks>
public sealed class FormulaStep
{
    internal FormulaStep(FormulaNode node, Value value, int stage)
    {
        Node = node;
        Value = value;
        Stage = stage;
    }

    /// <summary>Gets the operation: a <see cref="FormulaBinary"/>, a <see cref="FormulaCall"/> or a <see cref="FormulaNegation"/>.</summary>
    public FormulaNode Node { get; }

    /// <summary>Gets the value the operation gave, as the calculation holds it: not rounded for the text of a step.</summary>
    public Value Value { get; }

    /// <summary>
    /// Gets the stage of the reduction at which the operation is written as its value: 1 for an operation on values
    /// alone - numbers, names, rows of tables -, and otherwise one more than the latest stage of its operands. A sign
    /// takes the stage of what it signs.
    /// </summary>
    public int Stage { get; }
}
