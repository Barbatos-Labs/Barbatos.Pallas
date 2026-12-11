// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// The binary operators of a formula (docs/FORMULAS.md §1).
/// </summary>
public enum FormulaOperator
{
    /// <summary><c>+</c>.</summary>
    Add = 0,

    /// <summary><c>-</c>, also written <c>−</c> (U+2212).</summary>
    Subtract = 1,

    /// <summary><c>*</c>, also written <c>×</c>, <c>·</c> or <c>⋅</c>.</summary>
    Multiply = 2,

    /// <summary><c>/</c>, also written <c>÷</c>.</summary>
    Divide = 3,

    /// <summary><c>^</c>, right-associative and binding tighter than a sign: <c>-x^2</c> is <c>-(x^2)</c>.</summary>
    Power = 4,
}
