// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using Barbatos.Pallas.Expressions;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// Why a formula gives no value, and where: the part of its tree, and the place in its text.
/// </summary>
/// <param name="Kind">What went wrong.</param>
/// <param name="Node">
/// The part of the formula that failed: the operation (<see cref="FormulaBinary"/>), the call of a function or of a missing
/// row (<see cref="FormulaCall"/>), the name that is not bound or not calculated (<see cref="FormulaName"/>), the number
/// that cannot be read (<see cref="FormulaNumber"/>). A drawing marks the boxes that lie within it
/// (<see cref="FormulaLayout.Node"/>).
/// </param>
/// <param name="Span">
/// Where in the text, for a cursor: the operator of a failed operation, and otherwise the span of <paramref name="Node"/>.
/// </param>
/// <param name="Name">
/// The name that is not bound or not calculated, or the table that has no such row; otherwise <see langword="null"/>.
/// </param>
public readonly record struct FormulaError(FormulaErrorKind Kind, FormulaNode Node, SourceSpan Span, string? Name = null);
