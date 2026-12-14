// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// A power: the exponent drawn smaller and raised after the base; also the power of ten of a number written <c>1e6</c>.
/// </summary>
public sealed class FormulaPower : FormulaLayout
{
    internal FormulaPower(FormulaLayout @base, FormulaLayout exponent, FormulaNode node)
        : base(node)
    {
        Base = @base;
        Exponent = exponent;
    }

    /// <summary>Gets the base.</summary>
    public FormulaLayout Base { get; }

    /// <summary>Gets the exponent.</summary>
    public FormulaLayout Exponent { get; }
}
