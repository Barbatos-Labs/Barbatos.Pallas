// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Brackets as tall as what they hold: the parentheses the author wrote, those of a function's arguments, the bars of an
/// absolute value.
/// </summary>
public sealed class FormulaFence : FormulaLayout
{
    internal FormulaFence(string open, FormulaLayout inner, string close, FormulaNode node)
        : base(node)
    {
        Open = open;
        Inner = inner;
        Close = close;
    }

    /// <summary>Gets the opening bracket: <c>(</c> or <c>|</c>.</summary>
    public string Open { get; }

    /// <summary>Gets what the brackets hold.</summary>
    public FormulaLayout Inner { get; }

    /// <summary>Gets the closing bracket: <c>)</c> or <c>|</c>.</summary>
    public string Close { get; }
}
