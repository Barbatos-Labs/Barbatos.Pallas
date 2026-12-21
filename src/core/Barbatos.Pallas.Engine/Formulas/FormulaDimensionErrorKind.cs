// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Engine;

/// <summary>
/// Why a formula has no dimension, or not the one expected of it (docs/FORMULAS.md §5).
/// </summary>
public enum FormulaDimensionErrorKind
{
    /// <summary>A name whose dimension the application does not give: the function that gives dimensions returned <see langword="null"/>.</summary>
    UnknownDimension = 0,

    /// <summary>
    /// Two quantities of different dimensions added, subtracted, or compared by <c>min</c> or <c>max</c>: a depth plus an
    /// area, <c>h + A_s</c>.
    /// </summary>
    Unlike = 1,

    /// <summary>
    /// A quantity with a dimension where only a pure number has a meaning: an exponent, <c>2^h</c>, or the argument of
    /// <c>exp</c>, <c>ln</c>, <c>log</c> or a trigonometric function, <c>ln(h)</c>.
    /// </summary>
    NotDimensionless = 2,

    /// <summary>
    /// A quantity with a dimension raised to an exponent calculated from names, <c>h^n</c>: its dimension depends on a
    /// value the check does not know.
    /// </summary>
    VariableExponent = 3,

    /// <summary>
    /// A quantity with a dimension raised to an exponent that is not a fraction of denominator 16 or less,
    /// <c>h^0.123</c>; or an exponent of a dimension beyond the range it holds, about ±1.28×10¹³.
    /// </summary>
    IrregularExponent = 4,

    /// <summary>The formula has a dimension, but not the one expected of it: a moment where the unit says a force.</summary>
    Mismatch = 5,
}
