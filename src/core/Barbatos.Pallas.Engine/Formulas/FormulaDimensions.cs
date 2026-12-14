// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Immutable;
using Barbatos.Pallas.Expressions;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// Checks the dimension of a formula read by <see cref="FormulaParser"/> from the dimensions of its names: that it adds
/// only like quantities, and that it has the dimension its unit says (docs/FORMULAS.md §5).
/// </summary>
/// <remarks>
/// <para>
/// A check of dimensions finds what no test of values does: a formula that adds a length to an area gives a number for
/// every input, and a wrong one. It needs no values, so an application can check every formula it has when it loads
/// them, from the units it keeps beside them (<see cref="UnitDimensions"/>). It stops at the first error, operands from
/// left to right, as evaluation does.
/// </para>
/// <para>
/// A written number is a pure number, except where the formulas of design codes write a quantity in numbers alone: in a
/// sum, a difference, or among the arguments of <c>min</c> and <c>max</c>, a part written in numbers alone is in the unit
/// of the quantity beside it - <c>h - 30</c> takes 30 mm from a depth in mm, <c>max(0, N)</c> compares a force with no
/// force - and a whole formula written in numbers alone has the dimension expected of it: a cover of <c>25</c> is 25 mm.
/// Without the exception the check would flag the formulas of every code; with it, it cannot see that a 30 written in
/// metres was meant in millimetres, which is a matter of scale, as kN against N is.
/// </para>
/// <para>
/// An exponent is a pure number, and a quantity with a dimension is raised only to a power written in numbers alone,
/// evaluated and read as a fraction of denominator 16 or less: <c>h^2</c>, <c>sqrt(A)</c>, <c>H^(3/4)</c>. The function
/// that gives the dimension of a name is asked for that of a list <c>sum</c> adds up and of a table <c>table</c> reads a
/// row of; a key, which picks the row, has none.
/// </para>
/// </remarks>
public static class FormulaDimensions
{
    /// <summary>Finds the dimension of a formula.</summary>
    /// <param name="formula">The formula: the <see cref="FormulaParseResult.Root"/> of a text that was read.</param>
    /// <param name="dimensionOf">
    /// The dimension of each name the formula uses as a number, a list or a table, or <see langword="null"/> for a name
    /// whose dimension is not known; often <see cref="UnitDimensions.TryParse"/> of the unit kept beside the name.
    /// </param>
    /// <returns>The dimension, or why there is none; a formula written in numbers alone is a pure number.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="formula"/> or <paramref name="dimensionOf"/> is <see langword="null"/>.</exception>
    public static FormulaDimensionResult Check(FormulaNode formula, Func<string, QuantityDimension?> dimensionOf)
    {
        ArgumentNullException.ThrowIfNull(formula);
        ArgumentNullException.ThrowIfNull(dimensionOf);
        FormulaDimensionCheck check = new(dimensionOf);
        FormulaDimensionCheck.Part? part = check.Walk(formula);
        return part is null ? FormulaDimensionResult.Failure(check.Error) : FormulaDimensionResult.Success(part.Value.Dimension);
    }

    /// <summary>Checks that a formula has the dimension expected of it, the dimension of its unit.</summary>
    /// <param name="formula">The formula: the <see cref="FormulaParseResult.Root"/> of a text that was read.</param>
    /// <param name="dimensionOf">
    /// The dimension of each name the formula uses as a number, a list or a table, or <see langword="null"/> for a name
    /// whose dimension is not known; often <see cref="UnitDimensions.TryParse"/> of the unit kept beside the name.
    /// </param>
    /// <param name="expected">The dimension the formula should have.</param>
    /// <returns>
    /// The expected dimension, or why the formula has none or another: <see cref="FormulaDimensionErrorKind.Mismatch"/>
    /// for another. A formula written in numbers alone has the expected dimension.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="formula"/> or <paramref name="dimensionOf"/> is <see langword="null"/>.</exception>
    public static FormulaDimensionResult Check(FormulaNode formula, Func<string, QuantityDimension?> dimensionOf, QuantityDimension expected)
    {
        ArgumentNullException.ThrowIfNull(formula);
        ArgumentNullException.ThrowIfNull(dimensionOf);
        FormulaDimensionCheck check = new(dimensionOf);
        FormulaDimensionCheck.Part? part = check.Walk(formula);
        if (part is null)
        {
            return FormulaDimensionResult.Failure(check.Error);
        }

        FormulaDimensionCheck.Part whole = part.Value;
        return whole.Literal || whole.Dimension == expected
            ? FormulaDimensionResult.Success(expected)
            : FormulaDimensionResult.Failure(new FormulaDimensionError(FormulaDimensionErrorKind.Mismatch, formula, formula.Span, whole.Dimension, expected));
    }

    /// <summary>Checks every formula of a sheet, in its order, against the dimension of the name it defines.</summary>
    /// <param name="sheet">The sheet: formulas that define names from one another.</param>
    /// <param name="dimensionOf">
    /// The dimension of each name, the names the sheet defines included, or <see langword="null"/> for a name whose
    /// dimension is not known; often <see cref="UnitDimensions.TryParse"/> of the unit kept beside the name.
    /// </param>
    /// <returns>
    /// The result of each formula with its name, in the order of <see cref="FormulaSheet.Names"/>: the dimension of the
    /// name, or why the formula has none or another.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="sheet"/> or <paramref name="dimensionOf"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// A name the sheet defines has the dimension given for it, which its formula must have, and the formulas after it use
    /// that dimension whether its formula has it or not: a mismatch is told once, at the formula that has it, and not again
    /// at every formula that uses its name. A name it defines with none given takes the dimension its formula has, so a
    /// sheet needs the units of its inputs and of its results and not of every name between; one whose formula has none
    /// either is unknown to the formulas after it (<see cref="FormulaDimensionErrorKind.UnknownDimension"/>).
    /// </remarks>
    public static ImmutableArray<KeyValuePair<string, FormulaDimensionResult>> Check(FormulaSheet sheet, Func<string, QuantityDimension?> dimensionOf)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(dimensionOf);
        Dictionary<string, QuantityDimension?> defined = new(StringComparer.Ordinal);
        QuantityDimension? DimensionOf(string name) => defined.TryGetValue(name, out QuantityDimension? dimension) ? dimension : dimensionOf(name);

        ImmutableArray<KeyValuePair<string, FormulaDimensionResult>>.Builder results =
            ImmutableArray.CreateBuilder<KeyValuePair<string, FormulaDimensionResult>>(sheet.Names.Length);
        foreach (string name in sheet.Names)
        {
            QuantityDimension? expected = dimensionOf(name);
            FormulaDimensionResult result = expected is null
                ? Check(sheet[name], DimensionOf)
                : Check(sheet[name], DimensionOf, expected.Value);
            defined.Add(name, result.Succeeded ? result.Dimension : expected);
            results.Add(KeyValuePair.Create(name, result));
        }

        return results.MoveToImmutable();
    }
}
