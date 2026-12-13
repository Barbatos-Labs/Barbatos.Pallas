// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// A piece of text of a drawn formula: a symbol or a run of one, a number, an operator, a function name, a separator or
/// a value.
/// </summary>
public sealed class FormulaAtom : FormulaLayout
{
    internal FormulaAtom(string text, FormulaAtomKind kind, FormulaNode node)
        : base(node)
    {
        Text = text;
        Kind = kind;
    }

    /// <summary>
    /// Gets the text, as <see cref="FormulaPrinter.PrintMath"/> writes it; a run of a symbol as
    /// <see cref="FormulaNotation.DrawnSymbol"/> gives it.
    /// </summary>
    public string Text { get; }

    /// <summary>Gets what the text is.</summary>
    public FormulaAtomKind Kind { get; }
}
