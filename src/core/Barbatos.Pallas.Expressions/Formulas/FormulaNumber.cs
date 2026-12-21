// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// A number as written in a formula: <c>12</c>, <c>0.50</c>, <c>1e6</c>, <c>2.5E-3</c>.
/// </summary>
/// <remarks>
/// A printed formula writes a number with the decimals it was written with, <c>0.50</c> as <c>0.50</c>, because the
/// decimals an engineer writes say how precise a coefficient is; the canonical form keeps them for the same reason.
/// </remarks>
public sealed class FormulaNumber : FormulaNode
{
    internal FormulaNumber(string text, string significand, int fractionDigits, int? exponent, SourceSpan span)
        : base(span, depth: 1)
    {
        Text = text;
        Significand = significand;
        FractionDigits = fractionDigits;
        Exponent = exponent;
    }

    /// <summary>Gets the number as written: <c>007.50e+03</c>.</summary>
    public string Text { get; }

    /// <summary>Gets the digits before the power of ten, without leading zeros: <c>7.50</c> for <c>007.50e+03</c>.</summary>
    public string Significand { get; }

    /// <summary>Gets how many digits follow the decimal point: 2 for <c>7.50</c>, 0 for <c>12</c>.</summary>
    public int FractionDigits { get; }

    /// <summary>Gets the power of ten written after <c>e</c>, or <see langword="null"/>: 3 for <c>7.50e+03</c>, −3 for <c>2.5E-3</c>.</summary>
    public int? Exponent { get; }

    /// <summary>The number 0, written where an empty list is added up.</summary>
    internal static FormulaNumber Zero(SourceSpan span) => new("0", "0", 0, null, span);
}
