// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using Barbatos.Pallas.Expressions;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// Why a formula has no dimension, or not the one expected of it, and where: the part of its tree, and the place in its
/// text.
/// </summary>
/// <param name="Kind">What went wrong.</param>
/// <param name="Node">
/// The part of the formula at fault, whose span <paramref name="Span"/> is but for a product that leaves the range, whose
/// operator it is. A drawing marks the boxes that lie within it (<see cref="FormulaLayout.Node"/>).
/// </param>
/// <param name="Span">
/// Where: the name of <see cref="FormulaDimensionErrorKind.UnknownDimension"/>; the term or the argument that differs
/// from those before it, for <see cref="FormulaDimensionErrorKind.Unlike"/>; the exponent or the argument with a
/// dimension, for <see cref="FormulaDimensionErrorKind.NotDimensionless"/>; the exponent, or the argument of
/// <c>sqrt</c>, for <see cref="FormulaDimensionErrorKind.VariableExponent"/> and
/// <see cref="FormulaDimensionErrorKind.IrregularExponent"/>, and the operator of a product that leaves the range; the
/// whole formula, for <see cref="FormulaDimensionErrorKind.Mismatch"/>.
/// </param>
/// <param name="Found">
/// The dimension found: of the term or argument that differs, of the exponent or argument with a dimension, of the
/// quantity raised to a power, or of the formula; <see cref="QuantityDimension.None"/> for an unknown dimension and a
/// product beyond the range.
/// </param>
/// <param name="Expected">
/// The dimension it should have had: that of the terms or arguments before it, or the one expected of the formula;
/// <see cref="QuantityDimension.None"/> otherwise.
/// </param>
/// <param name="Name">The name whose dimension is unknown; otherwise <see langword="null"/>.</param>
public readonly record struct FormulaDimensionError(
    FormulaDimensionErrorKind Kind,
    FormulaNode Node,
    SourceSpan Span,
    QuantityDimension Found,
    QuantityDimension Expected,
    string? Name = null);
