// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Diagnostics.CodeAnalysis;

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// The result of making a sheet of formulas: the sheet, or the first reason there is none (<see cref="FormulaSheet.Create"/>).
/// </summary>
/// <remarks>
/// Errors are returned rather than thrown: formulas come from data, a rule pack or a file, and a cycle among them is a
/// finding to report where they are written, not a fault of the program that reads them.
/// </remarks>
public sealed class FormulaSheetResult
{
    internal FormulaSheetResult(FormulaSheet? sheet, FormulaSheetError? error)
    {
        Sheet = sheet;
        Error = error;
    }

    /// <summary>Gets the sheet, or <see langword="null"/> when the formulas do not make one.</summary>
    public FormulaSheet? Sheet { get; }

    /// <summary>Gets the first error, or <see langword="null"/> when the formulas make a sheet.</summary>
    public FormulaSheetError? Error { get; }

    /// <summary>Gets a value indicating whether <see cref="Sheet"/> holds a sheet.</summary>
    [MemberNotNullWhen(true, nameof(Sheet))]
    public bool Succeeded => Sheet is not null;
}
