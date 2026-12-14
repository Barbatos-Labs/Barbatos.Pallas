// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// A name in a formula: a number it is evaluated with, or the list, the table or the key a function argument names.
/// </summary>
public sealed class FormulaName : FormulaNode
{
    internal FormulaName(string name, FormulaNameRole role, SourceSpan span)
        : base(span, depth: 1)
    {
        Name = name;
        Role = role;
    }

    /// <summary>Gets the name as written, in Unicode normalization form C: <c>h0</c>, <c>γ_f</c>, <c>A′s</c>.</summary>
    public string Name { get; }

    /// <summary>Gets what the name stands for, which decides what it must be bound to.</summary>
    public FormulaNameRole Role { get; }
}
