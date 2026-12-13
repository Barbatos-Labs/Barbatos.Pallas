// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using Barbatos.Pallas.Expressions;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// Why a formula gives no value (docs/FORMULAS.md §4).
/// </summary>
public enum FormulaErrorKind
{
    /// <summary>A division by zero, and zero raised to a negative power, which divides by zero: <c>a/0</c>, <c>0^-1</c>.</summary>
    DivisionByZero = 0,

    /// <summary>
    /// An argument outside the domain of its function or operator: <c>sqrt(-1)</c>, <c>ln(0)</c>, <c>asin(2)</c>,
    /// <c>tan</c> at an odd multiple of π/2, and a negative number raised to a power that is not whole:
    /// <c>(-8)^0.5</c>, and <c>(-8)^(1/3)</c> too.
    /// </summary>
    /// <remarks>
    /// The calculator takes the real root of a negative number for an exponent that is a fraction of odd denominator;
    /// a formula does not, because an exponent calculated from data is that fraction only by the accident of its last
    /// digit (docs/FORMULAS.md §4).
    /// </remarks>
    OutOfDomain = 1,

    /// <summary>
    /// A result beyond the range of <see cref="double"/>, about ±1.8×10³⁰⁸: <c>exp(1000)</c>, <c>1e200*1e200</c>; or a
    /// number written beyond it, <c>1e400</c>.
    /// </summary>
    OutOfRange = 2,

    /// <summary>A name the bindings do not hold in the role the formula uses it in: a number, a list, a table or a key.</summary>
    UnboundName = 3,

    /// <summary>The text bound to the key names no row of the table: <c>table(T, k)</c>.</summary>
    MissingRow = 4,

    /// <summary>
    /// A name a formula of the sheet defines, whose formula gave no value: <c>xi</c> in <c>As = xi*Rb*b*h0/Rs</c> when
    /// <c>xi = 1 - sqrt(1 - 2*am)</c> is outside its domain (<see cref="FormulaEvaluator.Calculate(FormulaSheet, FormulaBindings)"/>).
    /// </summary>
    /// <remarks>The error of that formula is its own result; the formulas that need it say only that it has no value.</remarks>
    UncalculatedName = 5,
}
