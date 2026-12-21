// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// The result of reading a formula: its tree and the names it uses, or the first error.
/// </summary>
public sealed class FormulaParseResult
{
    internal FormulaParseResult(string text, FormulaNode? root, FormulaDiagnostic? diagnostic)
    {
        Text = text;
        Root = root;
        Diagnostic = diagnostic;

        ImmutableArray<string>.Builder numbers = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<string>.Builder lists = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<string>.Builder tables = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<string>.Builder keys = ImmutableArray.CreateBuilder<string>();
        if (root is not null)
        {
            Collect(root, numbers, lists, tables, keys);
        }

        Numbers = numbers.ToImmutable();
        Lists = lists.ToImmutable();
        Tables = tables.ToImmutable();
        Keys = keys.ToImmutable();
    }

    /// <summary>Gets the text that was read, after Unicode normalization; spans index into it.</summary>
    public string Text { get; }

    /// <summary>Gets the tree, or <see langword="null"/> when the text could not be read.</summary>
    public FormulaNode? Root { get; }

    /// <summary>Gets the first error, or <see langword="null"/> when the text was read.</summary>
    public FormulaDiagnostic? Diagnostic { get; }

    /// <summary>Gets a value indicating whether <see cref="Root"/> holds a tree.</summary>
    [MemberNotNullWhen(true, nameof(Root))]
    public bool Succeeded => Root is not null;

    /// <summary>Gets the names the formula uses as numbers, each once, in the order they first appear.</summary>
    /// <remarks>What a rule pack checks a formula against: each must be an input, a constant or an earlier result.</remarks>
    public ImmutableArray<string> Numbers { get; }

    /// <summary>Gets the names the formula uses as lists, inside <c>sum</c>, each once, in the order they first appear.</summary>
    public ImmutableArray<string> Lists { get; }

    /// <summary>Gets the names the formula uses as tables, inside <c>table</c>, each once, in the order they first appear.</summary>
    public ImmutableArray<string> Tables { get; }

    /// <summary>Gets the names the formula uses as keys, inside <c>table</c>, each once, in the order they first appear.</summary>
    public ImmutableArray<string> Keys { get; }

    private static void Collect(
        FormulaNode node,
        ImmutableArray<string>.Builder numbers,
        ImmutableArray<string>.Builder lists,
        ImmutableArray<string>.Builder tables,
        ImmutableArray<string>.Builder keys)
    {
        switch (node)
        {
            case FormulaName name:
                ImmutableArray<string>.Builder names = name.Role switch
                {
                    FormulaNameRole.List => lists,
                    FormulaNameRole.Table => tables,
                    FormulaNameRole.Key => keys,
                    _ => numbers,
                };

                if (!names.Contains(name.Name))
                {
                    names.Add(name.Name);
                }

                break;
            case FormulaNegation negation:
                Collect(negation.Operand, numbers, lists, tables, keys);
                break;
            case FormulaGroup group:
                Collect(group.Inner, numbers, lists, tables, keys);
                break;
            case FormulaBinary binary:
                Collect(binary.Left, numbers, lists, tables, keys);
                Collect(binary.Right, numbers, lists, tables, keys);
                break;
            case FormulaCall call:
                foreach (FormulaNode argument in call.Arguments)
                {
                    Collect(argument, numbers, lists, tables, keys);
                }

                break;
        }
    }
}
