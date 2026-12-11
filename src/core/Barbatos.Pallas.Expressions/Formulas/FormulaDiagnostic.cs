// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Why the text of a formula cannot be read, and where.
/// </summary>
/// <param name="Code">What is wrong.</param>
/// <param name="Span">
/// Where: the character, the token or the construct at fault, or an empty span at the end when the text ends too soon.
/// </param>
public readonly record struct FormulaDiagnostic(FormulaErrorCode Code, SourceSpan Span);
