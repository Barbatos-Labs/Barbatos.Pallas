// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Immutable;

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Pieces of a drawn formula side by side, read from left to right: <c>a + b</c> is a row of three.
/// </summary>
/// <remarks>A row holds at least two pieces and never another row: rows are merged, so <c>a × b × c</c> is one row of five.</remarks>
public sealed class FormulaRow : FormulaLayout
{
    internal FormulaRow(ImmutableArray<FormulaLayout> items, FormulaNode node)
        : base(node)
    {
        Items = items;
    }

    /// <summary>Gets the pieces, from left to right.</summary>
    public ImmutableArray<FormulaLayout> Items { get; }
}
