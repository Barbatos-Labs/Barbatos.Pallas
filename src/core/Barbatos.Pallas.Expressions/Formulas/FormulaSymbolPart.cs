// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// A run of the symbol of a name as it is drawn: on the line, or set lower and smaller as a subscript
/// (<see cref="FormulaNotation.DrawnSymbol"/>).
/// </summary>
/// <param name="Text">The characters of the run: <c>h</c>, or the <c>0</c> of h₀.</param>
/// <param name="IsSubscript">Whether the run is set lower and smaller than the line, after the run before it.</param>
/// <remarks>
/// A standard writes a symbol in runs: h₀ is <c>h</c> and a subscript <c>0</c>, the area of compressed reinforcement
/// <c>A′</c> and a subscript <c>s</c>; a symbol may hold several subscripts, and text after one. Each run is drawn as a
/// <see cref="FormulaAtom"/> of kind <see cref="FormulaAtomKind.Symbol"/> or <see cref="FormulaAtomKind.Subscript"/>.
/// </remarks>
public readonly record struct FormulaSymbolPart(string Text, bool IsSubscript);
