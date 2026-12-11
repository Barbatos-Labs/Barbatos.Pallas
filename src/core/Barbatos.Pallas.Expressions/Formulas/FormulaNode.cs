// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// A node of the immutable tree of a formula.
/// </summary>
/// <remarks>
/// The set of node types is closed, so a <c>switch</c> over them is complete, and a tree is only ever read from text by
/// <see cref="FormulaParser"/>: it keeps the parentheses the author wrote (<see cref="FormulaGroup"/>), which is why it
/// prints back to text that reads as the same tree, and to the same text whatever the spacing and the spelling of the
/// operators were. Numbers stay text: their value is the engine's business (docs/PRECISION.md §3).
/// </remarks>
public abstract class FormulaNode
{
    private protected FormulaNode(SourceSpan span, int depth)
    {
        Span = span;
        Depth = depth;
    }

    /// <summary>Gets where the node is in the text it was read from.</summary>
    public SourceSpan Span { get; }

    /// <summary>Gets how many levels the tree under the node has, the node included: 1 for a number or a name.</summary>
    internal int Depth { get; }

    /// <summary>Returns the formula in canonical form, as <see cref="FormulaPrinter.Print"/> writes it.</summary>
    /// <returns>The canonical text.</returns>
    public override string ToString() => FormulaPrinter.Print(this);
}
