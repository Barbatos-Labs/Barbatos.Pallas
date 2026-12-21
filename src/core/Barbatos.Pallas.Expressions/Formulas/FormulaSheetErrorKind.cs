// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Why formulas do not make a sheet (<see cref="FormulaSheet.Create"/>).
/// </summary>
public enum FormulaSheetErrorKind
{
    /// <summary>Two formulas define one name.</summary>
    DuplicateName = 0,

    /// <summary>
    /// A name whose formula needs its own value, directly or through the formulas of the names it uses:
    /// <c>a = b + 1</c> with <c>b = 2*a</c>, or <c>a = a + 1</c>. No order calculates it.
    /// </summary>
    Cycle = 1,

    /// <summary>
    /// A name a formula defines, which is a number, used as a list, a table or a key: <c>sum(a)</c> where a formula
    /// defines <c>a</c>.
    /// </summary>
    NotANumber = 2,
}
