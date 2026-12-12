// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Engine;

/// <summary>
/// The outcome of checking the dimension of a formula: its dimension, or the error that stopped the check.
/// </summary>
/// <remarks>Errors are returned rather than thrown: a formula whose units disagree is a finding to report, not a fault.</remarks>
public readonly record struct FormulaDimensionResult
{
    private FormulaDimensionResult(QuantityDimension dimension, FormulaDimensionError? error)
    {
        Dimension = dimension;
        Error = error;
    }

    /// <summary>Gets the dimension of the formula; meaningful only when <see cref="Succeeded"/>.</summary>
    public QuantityDimension Dimension { get; }

    /// <summary>Gets the error, or <see langword="null"/> when the formula has a dimension, and the one expected of it if one was.</summary>
    public FormulaDimensionError? Error { get; }

    /// <summary>Gets a value indicating whether the formula has a dimension, and the one expected of it if one was.</summary>
    public bool Succeeded => Error is null;

    internal static FormulaDimensionResult Success(QuantityDimension dimension) => new(dimension, null);

    internal static FormulaDimensionResult Failure(FormulaDimensionError error) => new(default, error);
}
