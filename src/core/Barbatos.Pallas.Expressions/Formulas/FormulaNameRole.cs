// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// What a name stands for in a formula, which decides what it is bound to when the formula is evaluated; also what an
/// argument of a <see cref="FormulaFunction"/> must be.
/// </summary>
public enum FormulaNameRole
{
    /// <summary>A number: <c>h0</c> in <c>M/(b*h0^2)</c>. An argument of this role is any expression.</summary>
    Number = 0,

    /// <summary>A list of numbers, which <c>sum</c> adds up: <c>L</c> in <c>sum(L)</c>.</summary>
    List = 1,

    /// <summary>A table of numbers by key, which <c>table</c> reads a row of: <c>T</c> in <c>table(T, k)</c>.</summary>
    Table = 2,

    /// <summary>A key, the text that picks the row of a table: <c>k</c> in <c>table(T, k)</c>.</summary>
    Key = 3,
}
