// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// A quotient drawn as a fraction: the numerator over a bar over the denominator.
/// </summary>
/// <remarks>
/// A quotient inside an exponent stays on one line, <c>x^(3/4)</c> being x with 3/4 raised, as a stacked fraction that
/// small would not read: there it is a <see cref="FormulaRow"/> with a <c>/</c>.
/// </remarks>
public sealed class FormulaFraction : FormulaLayout
{
    internal FormulaFraction(FormulaLayout numerator, FormulaLayout denominator, FormulaNode node)
        : base(node)
    {
        Numerator = numerator;
        Denominator = denominator;
    }

    /// <summary>Gets what is above the bar.</summary>
    public FormulaLayout Numerator { get; }

    /// <summary>Gets what is under the bar.</summary>
    public FormulaLayout Denominator { get; }
}
