// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// A minus sign before an operand: <c>-x</c>, and <c>-x^2</c>, which is <c>-(x^2)</c>.
/// </summary>
public sealed class FormulaNegation : FormulaNode
{
    internal FormulaNegation(FormulaNode operand, SourceSpan span)
        : base(span, operand.Depth + 1)
    {
        Operand = operand;
    }

    /// <summary>Gets what is negated.</summary>
    public FormulaNode Operand { get; }
}
