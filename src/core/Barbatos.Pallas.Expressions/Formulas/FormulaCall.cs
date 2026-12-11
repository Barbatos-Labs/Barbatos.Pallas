// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Immutable;

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// A function and its arguments: <c>max(a, b)</c>, <c>sqrt(x)</c>, <c>sum(L)</c>, <c>table(T, k)</c>.
/// </summary>
/// <remarks>
/// The parser checks the count of the arguments and their roles against the function: an argument of
/// <c>sum</c> or <c>table</c> is a <see cref="FormulaName"/> of role <see cref="FormulaNameRole.List"/>,
/// <see cref="FormulaNameRole.Table"/> or <see cref="FormulaNameRole.Key"/>.
/// </remarks>
public sealed class FormulaCall : FormulaNode
{
    internal FormulaCall(FormulaFunction function, ImmutableArray<FormulaNode> arguments, SourceSpan span)
        : base(span, arguments.Max(argument => argument.Depth) + 1)
    {
        Function = function;
        Arguments = arguments;
    }

    /// <summary>Gets the function.</summary>
    public FormulaFunction Function { get; }

    /// <summary>Gets the arguments, as many as the function takes.</summary>
    public ImmutableArray<FormulaNode> Arguments { get; }
}
