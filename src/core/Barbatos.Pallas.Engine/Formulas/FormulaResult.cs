// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using Barbatos.Pallas.Expressions;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// The outcome of evaluating a formula: a value, or the error that stopped it.
/// </summary>
/// <remarks>Errors are returned rather than thrown: a formula that cannot be evaluated is a result to report, not a fault.</remarks>
public readonly record struct FormulaResult
{
    private FormulaResult(Value value, FormulaError? error)
    {
        Value = value;
        Error = error;
    }

    /// <summary>Gets the value, a real number; meaningful only when <see cref="Succeeded"/>.</summary>
    /// <remarks>
    /// <see cref="Engine.Value.IsExact"/> tells whether it was computed in <see cref="decimal"/> from decimal input,
    /// never through <see cref="double"/>: rounded at most at the 28th digit, as a quotient such as <c>1/3</c> is.
    /// </remarks>
    public Value Value { get; }

    /// <summary>Gets the error, or <see langword="null"/> when the formula gave a value.</summary>
    public FormulaError? Error { get; }

    /// <summary>Gets a value indicating whether the formula gave a value.</summary>
    public bool Succeeded => Error is null;

    internal static FormulaResult Success(Value value) => new(value, null);

    internal static FormulaResult Failure(FormulaErrorKind kind, FormulaNode node, SourceSpan span, string? name = null) =>
        new(default, new FormulaError(kind, node, span, name));
}
