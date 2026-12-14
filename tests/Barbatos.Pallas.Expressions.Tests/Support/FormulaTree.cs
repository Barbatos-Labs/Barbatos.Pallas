// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions.Tests.Support;

/// <summary>
/// The parts of a formula's tree, for tests that check a part is one of the formula's own.
/// </summary>
internal static class FormulaTree
{
    /// <summary>Every node of a tree, each before the nodes under it, operands from left to right.</summary>
    public static IEnumerable<FormulaNode> Nodes(FormulaNode root)
    {
        Stack<FormulaNode> pending = new([root]);
        while (pending.Count > 0)
        {
            FormulaNode node = pending.Pop();
            yield return node;
            IEnumerable<FormulaNode> children = node switch
            {
                FormulaGroup group => [group.Inner],
                FormulaNegation negation => [negation.Operand],
                FormulaBinary binary => [binary.Left, binary.Right],
                FormulaCall call => call.Arguments,
                _ => [],
            };

            foreach (FormulaNode child in children.Reverse())
            {
                pending.Push(child);
            }
        }
    }
}
