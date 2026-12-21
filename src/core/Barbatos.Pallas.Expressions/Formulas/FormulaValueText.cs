// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// A value written in place of a name when a formula is printed with its values (<see cref="FormulaNotation.ValueOf"/>).
/// </summary>
/// <remarks>
/// The sign is given apart from the text because the printer puts a negative value in parentheses next to an operator,
/// <c>10 − (−5)</c>, whichever way the text writes a minus sign.
/// </remarks>
public sealed class FormulaValueText
{
    /// <summary>Initializes a value as text.</summary>
    /// <param name="text">The value as it is to be read: <c>−5</c>, <c>60.00</c>, <c>1.5×10^-20</c>.</param>
    /// <param name="isNegative">Whether the value is below zero.</param>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <see langword="null"/>.</exception>
    public FormulaValueText(string text, bool isNegative)
    {
        ArgumentNullException.ThrowIfNull(text);
        Text = text;
        IsNegative = isNegative;
    }

    /// <summary>Gets the value as it is to be read.</summary>
    public string Text { get; }

    /// <summary>Gets a value indicating whether the value is below zero.</summary>
    public bool IsNegative { get; }

    /// <summary>Returns the value as text.</summary>
    /// <returns><see cref="Text"/>.</returns>
    public override string ToString() => Text;
}
