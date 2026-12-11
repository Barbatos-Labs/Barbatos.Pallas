// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using Barbatos.Pallas.Expressions;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// Why a formula gives no value, and where in its text.
/// </summary>
/// <param name="Kind">What went wrong.</param>
/// <param name="Span">
/// Where: the operator of a failed operation, the call of a failed function or of a missing row, the name that is not
/// bound, the number that cannot be read.
/// </param>
/// <param name="Name">The name that is not bound, or the table that has no such row; otherwise <see langword="null"/>.</param>
public readonly record struct FormulaError(FormulaErrorKind Kind, SourceSpan Span, string? Name = null);
