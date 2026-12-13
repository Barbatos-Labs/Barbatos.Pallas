// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// A square root: the radical sign with a bar over what is under it.
/// </summary>
public sealed class FormulaRoot : FormulaLayout
{
    internal FormulaRoot(FormulaLayout radicand, FormulaNode node)
        : base(node)
    {
        Radicand = radicand;
    }

    /// <summary>Gets what is under the root.</summary>
    public FormulaLayout Radicand { get; }
}
