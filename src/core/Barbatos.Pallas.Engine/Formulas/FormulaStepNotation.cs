// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using Barbatos.Pallas.Expressions;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// A <see cref="FormulaNotation"/> that writes the values of steps of a calculation in place of the parts they calculate,
/// as a calculation sheet reduces a long formula: <c>1 − √(1 − 2 × 0.183)</c> becomes <c>1 − √(0.634)</c> with the steps
/// of stage 2 and below, and <c>1 − 0.796</c> with those of stage 3.
/// </summary>
/// <remarks>
/// <para>
/// The steps come from <see cref="FormulaEvaluator.Trace"/>, and the notation is given those to write, usually every step
/// up to a stage: <c>trace.Steps.Where(step =&gt; step.Stage &lt;= stage)</c>. Everything else - how names and numbers
/// read, the values of names - is the notation it is given, a <see cref="FormulaValueNotation"/> for a formula printed
/// with its values.
/// </para>
/// <para>
/// A step is written as the value the calculation holds, in the format given, and the next stage is calculated from that
/// value, not from its text: a checker who recalculates from rounded text may differ in the last digit shown, as on any
/// calculation sheet. The parentheses around a part are part of it, and go with it: <c>(a + b) × c</c> becomes
/// <c>5 × c</c>.
/// </para>
/// </remarks>
public sealed class FormulaStepNotation : FormulaNotation
{
    private readonly Dictionary<FormulaNode, FormulaStep> _steps = [];
    private readonly Func<FormulaStep, string> _format;
    private readonly FormulaNotation _notation;

    /// <summary>Initializes a notation that writes each step in a number format of the calculator.</summary>
    /// <param name="steps">The steps to write as values.</param>
    /// <param name="format">The number format: <see cref="NumberFormat.Fix(int)"/> for a fixed count of decimals, <see cref="NumberFormat.Norm1"/> for ten significant digits.</param>
    /// <param name="notation">How names and numbers read, and their values; <see cref="FormulaNotation.Default"/> when omitted.</param>
    /// <exception cref="ArgumentNullException"><paramref name="steps"/> is <see langword="null"/> or holds <see langword="null"/>.</exception>
    /// <remarks>A negative value is written with the sign the printer writes, <c>−</c> (U+2212).</remarks>
    public FormulaStepNotation(IEnumerable<FormulaStep> steps, NumberFormat format, FormulaNotation? notation = null)
        : this(steps, step => FormulaValueNotation.Signed(NumberText.Format(step.Value, format)), notation)
    {
    }

    /// <summary>Initializes a notation that writes each step as a function says.</summary>
    /// <param name="steps">The steps to write as values.</param>
    /// <param name="format">Writes the value of a step; the step tells what it calculates, and at what stage.</param>
    /// <param name="notation">How names and numbers read, and their values; <see cref="FormulaNotation.Default"/> when omitted.</param>
    /// <exception cref="ArgumentNullException"><paramref name="steps"/> or <paramref name="format"/> is <see langword="null"/>, or <paramref name="steps"/> holds <see langword="null"/>.</exception>
    public FormulaStepNotation(IEnumerable<FormulaStep> steps, Func<FormulaStep, string> format, FormulaNotation? notation = null)
    {
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(format);
        foreach (FormulaStep step in steps)
        {
            ArgumentNullException.ThrowIfNull(step, nameof(steps));
            _steps[step.Node] = step;
        }

        _format = format;
        _notation = notation ?? Default;
    }

    /// <inheritdoc/>
    public override string ArgumentSeparator => _notation.ArgumentSeparator;

    /// <inheritdoc/>
    public override string Symbol(FormulaName name) => _notation.Symbol(name);

    /// <inheritdoc/>
    public override IReadOnlyList<FormulaSymbolPart>? DrawnSymbol(FormulaName name) => _notation.DrawnSymbol(name);

    /// <inheritdoc/>
    public override string Table(FormulaName table, FormulaName key) => _notation.Table(table, key);

    /// <inheritdoc/>
    public override string Number(FormulaNumber number) => _notation.Number(number);

    /// <inheritdoc/>
    public override FormulaValueText? ValueOf(FormulaName name) => _notation.ValueOf(name);

    /// <inheritdoc/>
    public override IReadOnlyList<FormulaValueText>? ValuesOf(FormulaName list) => _notation.ValuesOf(list);

    /// <inheritdoc/>
    public override FormulaValueText? RowOf(FormulaName table, FormulaName key) => _notation.RowOf(table, key);

    /// <summary>
    /// Returns the value of the step that calculates a part, written by the format, or what the notation it was given
    /// returns when no step given calculates it.
    /// </summary>
    /// <param name="part">A part of the formula; the parentheses of a group are those of the part they hold.</param>
    /// <returns>The value as text, or <see langword="null"/>.</returns>
    public override FormulaValueText? ResultOf(FormulaNode part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return _steps.TryGetValue(FormulaComputation.Unwrapped(part), out FormulaStep? step)
            ? new FormulaValueText(_format(step), FormulaComputation.IsNegative(step.Value))
            : _notation.ResultOf(part);
    }
}
