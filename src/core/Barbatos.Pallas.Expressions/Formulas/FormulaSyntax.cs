// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Frozen;
using System.Collections.Immutable;

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// What the text of a formula may call beyond numbers, names and operators: the functions it allows.
/// </summary>
/// <remarks>
/// A rule pack or a form allows a set of functions and refuses any other, so that a formula reviewed by an engineer
/// calls nothing they did not expect to find in it. <see cref="Standard"/> allows every <see cref="FormulaFunction"/>; a
/// syntax of one's own allows fewer. Where it is called, a function the syntax does not allow is an
/// <see cref="FormulaErrorCode.UnknownFunction"/>; anywhere else its name is a name like any other.
/// </remarks>
public sealed class FormulaSyntax
{
    private readonly FrozenDictionary<string, FormulaFunction> _functionsByName;

    /// <summary>Initializes a syntax that allows a set of functions.</summary>
    /// <param name="functions">The functions a formula may call; a function listed twice is allowed once.</param>
    /// <exception cref="ArgumentNullException"><paramref name="functions"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="functions"/> holds <see langword="null"/>.</exception>
    public FormulaSyntax(IEnumerable<FormulaFunction> functions)
    {
        ArgumentNullException.ThrowIfNull(functions);
        ImmutableArray<FormulaFunction> distinct = [.. functions.Distinct()];
        if (distinct.Contains(null!))
        {
            throw new ArgumentException("A syntax allows no null function.", nameof(functions));
        }

        Functions = distinct;
        _functionsByName = distinct.ToFrozenDictionary(function => function.Name, StringComparer.Ordinal);
    }

    /// <summary>Gets the syntax that allows every function.</summary>
    public static FormulaSyntax Standard { get; } = new(
    [
        FormulaFunction.Abs,
        FormulaFunction.Sqrt,
        FormulaFunction.Min,
        FormulaFunction.Max,
        FormulaFunction.Floor,
        FormulaFunction.Ceiling,
        FormulaFunction.Sum,
        FormulaFunction.Table,
        FormulaFunction.Exp,
        FormulaFunction.Ln,
        FormulaFunction.Log,
        FormulaFunction.Sin,
        FormulaFunction.Cos,
        FormulaFunction.Tan,
        FormulaFunction.Asin,
        FormulaFunction.Acos,
        FormulaFunction.Atan,
    ]);

    /// <summary>Gets the functions a formula may call, in the order they were given.</summary>
    public ImmutableArray<FormulaFunction> Functions { get; }

    /// <summary>Returns the function a name calls, or <see langword="null"/> when the syntax allows none of that name.</summary>
    internal FormulaFunction? Find(string name) => _functionsByName.GetValueOrDefault(name);
}
