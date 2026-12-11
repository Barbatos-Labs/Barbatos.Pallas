// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Parentheses the author wrote: <c>(a+b)</c>.
/// </summary>
/// <remarks>
/// They are kept, needed or not, because a formula is printed for an engineer to check against the standard it comes
/// from, as its author wrote it: <c>k*(a*b)/c</c> is not printed <c>k*a*b/c</c>.
/// </remarks>
public sealed class FormulaGroup : FormulaNode
{
    internal FormulaGroup(FormulaNode inner, SourceSpan span)
        : base(span, inner.Depth + 1)
    {
        Inner = inner;
    }

    /// <summary>Gets what the parentheses hold.</summary>
    public FormulaNode Inner { get; }
}
