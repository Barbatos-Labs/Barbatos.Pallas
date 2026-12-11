// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Two operands and the operator between them: <c>a+b</c>, <c>M/(b*h0^2)</c>.
/// </summary>
public sealed class FormulaBinary : FormulaNode
{
    internal FormulaBinary(FormulaOperator @operator, FormulaNode left, FormulaNode right, SourceSpan operatorSpan)
        : base(SourceSpan.Covering(left.Span, right.Span), Math.Max(left.Depth, right.Depth) + 1)
    {
        Operator = @operator;
        Left = left;
        Right = right;
        OperatorSpan = operatorSpan;
    }

    /// <summary>Gets the operator.</summary>
    public FormulaOperator Operator { get; }

    /// <summary>Gets the left operand; the base of a power.</summary>
    public FormulaNode Left { get; }

    /// <summary>Gets the right operand; the exponent of a power.</summary>
    public FormulaNode Right { get; }

    /// <summary>Gets where the operator is written, which is where an error of the operation is reported.</summary>
    public SourceSpan OperatorSpan { get; }
}
