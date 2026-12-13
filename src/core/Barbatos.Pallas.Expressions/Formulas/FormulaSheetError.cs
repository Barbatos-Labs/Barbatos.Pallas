// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Immutable;

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Why formulas do not make a sheet, and where (<see cref="FormulaSheet.Create"/>).
/// </summary>
public sealed class FormulaSheetError
{
    internal FormulaSheetError(FormulaSheetErrorKind kind, string name, FormulaNode node, ImmutableArray<string> cycle)
    {
        Kind = kind;
        Name = name;
        Node = node;
        Cycle = cycle;
    }

    /// <summary>Gets what is wrong.</summary>
    public FormulaSheetErrorKind Kind { get; }

    /// <summary>
    /// Gets the name whose formula is at fault: the name defined a second time, the name whose formula closes the cycle,
    /// or the name whose formula uses a defined name as a list, a table or a key.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets where in that formula: the whole formula given second for the name; the use of the name that closes the cycle;
    /// the use of the defined name as a list, a table or a key.
    /// </summary>
    public FormulaNode Node { get; }

    /// <summary>Gets where in the text of that formula, the span of <see cref="Node"/>.</summary>
    public SourceSpan Span => Node.Span;

    /// <summary>
    /// Gets the names of a cycle, from the first reached: the formula of each uses the next, and that of the last, which
    /// is <see cref="Name"/>, uses the first. Empty for any other error.
    /// </summary>
    public ImmutableArray<string> Cycle { get; }
}
