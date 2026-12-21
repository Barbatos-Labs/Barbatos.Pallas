// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Formulas that define names from one another, as the formulas of a calculation sheet do, in the order they are
/// calculated: each after the formulas of the names it uses (docs/FORMULAS.md §7).
/// </summary>
/// <remarks>
/// <para>
/// A design check is a chain of formulas: <c>am = M/(Rb*b*h0^2)</c>, then <c>xi = 1 - sqrt(1 - 2*am)</c>, then
/// <c>As = xi*Rb*b*h0/Rs</c>. A sheet holds them by the name each defines and finds, once and when it is made, what an
/// application would otherwise work out by hand for every edit: the order to calculate them in, a name defined twice, a
/// name that depends on its own value through others. The names its formulas use and none defines are its inputs
/// (<see cref="Inputs"/>, <see cref="Lists"/>, <see cref="Tables"/>, <see cref="Keys"/>), which each calculation binds.
/// </para>
/// <para>
/// The order is the order the formulas are given in wherever that order calculates, and a formula needed earlier is
/// moved to just before the first that needs it: a sheet written in order is calculated, and printed, as written.
/// </para>
/// <para>
/// A sheet holds no values. It is made once, when its formulas are read, and calculated as often as its inputs change
/// (<c>FormulaEvaluator.Calculate</c>, in Barbatos.Pallas.Engine). It is immutable, and safe to share between threads.
/// </para>
/// </remarks>
public sealed class FormulaSheet
{
    // The state of a name in the search for the order: reached and not yet placed, or placed.
    private const int OnPath = 1;
    private const int Placed = 2;

    private readonly Dictionary<string, FormulaNode> _formulas;
    private readonly Dictionary<string, ImmutableArray<string>> _uses;
    private readonly Dictionary<string, ImmutableArray<string>> _usedBy;

    private FormulaSheet(Dictionary<string, FormulaNode> formulas, Dictionary<string, List<FormulaName>> occurrences, ImmutableArray<string> names)
    {
        _formulas = formulas;
        Names = names;
        _uses = new Dictionary<string, ImmutableArray<string>>(StringComparer.Ordinal);
        Dictionary<string, ImmutableArray<string>.Builder> usedBy = new(StringComparer.Ordinal);
        ImmutableArray<string>.Builder inputs = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<string>.Builder lists = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<string>.Builder tables = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<string>.Builder keys = ImmutableArray.CreateBuilder<string>();
        foreach (string name in names)
        {
            ImmutableArray<string>.Builder uses = ImmutableArray.CreateBuilder<string>();
            foreach (FormulaName use in occurrences[name])
            {
                ImmutableArray<string>.Builder role = use.Role switch
                {
                    FormulaNameRole.List => lists,
                    FormulaNameRole.Table => tables,
                    FormulaNameRole.Key => keys,
                    _ => inputs,
                };

                if (!formulas.ContainsKey(use.Name) && !role.Contains(use.Name))
                {
                    role.Add(use.Name);
                }

                if (!uses.Contains(use.Name))
                {
                    uses.Add(use.Name);
                    if (!usedBy.TryGetValue(use.Name, out ImmutableArray<string>.Builder? users))
                    {
                        users = ImmutableArray.CreateBuilder<string>();
                        usedBy.Add(use.Name, users);
                    }

                    users.Add(name);
                }
            }

            _uses.Add(name, uses.ToImmutable());
        }

        _usedBy = usedBy.ToDictionary(pair => pair.Key, pair => pair.Value.ToImmutable(), StringComparer.Ordinal);
        Inputs = inputs.ToImmutable();
        Lists = lists.ToImmutable();
        Tables = tables.ToImmutable();
        Keys = keys.ToImmutable();
    }

    /// <summary>Gets the names the formulas define, in the order they are calculated.</summary>
    public ImmutableArray<string> Names { get; }

    /// <summary>
    /// Gets the names the formulas use as numbers and none defines, each once, in the order they first appear in the
    /// formulas taken in the order they are calculated: the numbers a calculation is given.
    /// </summary>
    public ImmutableArray<string> Inputs { get; }

    /// <summary>
    /// Gets the names the formulas use as lists, inside <c>sum</c>, each once, in the order they first appear. A formula
    /// defines a number, so each is given to a calculation, as <see cref="Tables"/> and <see cref="Keys"/> are.
    /// </summary>
    public ImmutableArray<string> Lists { get; }

    /// <summary>Gets the names the formulas use as tables, inside <c>table</c>, each once, in the order they first appear.</summary>
    public ImmutableArray<string> Tables { get; }

    /// <summary>Gets the names the formulas use as keys, inside <c>table</c>, each once, in the order they first appear.</summary>
    public ImmutableArray<string> Keys { get; }

    /// <summary>Gets the formula that defines a name.</summary>
    /// <param name="name">A name of <see cref="Names"/>.</param>
    /// <returns>The formula.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="KeyNotFoundException">No formula of the sheet defines <paramref name="name"/>.</exception>
    public FormulaNode this[string name] => TryGetFormula(name, out FormulaNode? formula)
        ? formula
        : throw new KeyNotFoundException($"No formula of the sheet defines \"{name}\".");

    /// <summary>Makes a sheet of formulas, each defining a name.</summary>
    /// <param name="formulas">
    /// Each name with the formula that defines it, the <see cref="FormulaParseResult.Root"/> of a text that was read, in
    /// the order the sheet is written in. A name is compared after Unicode normalization (form C), as a formula reads it.
    /// </param>
    /// <returns>The sheet, or the first reason the formulas make none: a name defined twice, in the order given; a name used as a list, a table or a key that a formula defines; a cycle.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="formulas"/> is <see langword="null"/>, or holds a <see langword="null"/> formula.</exception>
    /// <exception cref="ArgumentException"><paramref name="formulas"/> holds a name that is <see langword="null"/> or empty.</exception>
    public static FormulaSheetResult Create(IEnumerable<KeyValuePair<string, FormulaNode>> formulas)
    {
        ArgumentNullException.ThrowIfNull(formulas);
        Dictionary<string, FormulaNode> defined = new(StringComparer.Ordinal);
        List<string> given = [];
        FormulaSheetError? error = null;
        foreach (KeyValuePair<string, FormulaNode> formula in formulas)
        {
            string name = NameOf(formula.Key, nameof(formulas));
            ArgumentNullException.ThrowIfNull(formula.Value, nameof(formulas));
            if (!defined.TryAdd(name, formula.Value))
            {
                error ??= new FormulaSheetError(FormulaSheetErrorKind.DuplicateName, name, formula.Value, []);
            }

            given.Add(name);
        }

        if (error is not null)
        {
            return new FormulaSheetResult(null, error);
        }

        Dictionary<string, List<FormulaName>> occurrences = new(StringComparer.Ordinal);
        foreach (string name in given)
        {
            List<FormulaName> found = [];
            Collect(defined[name], found);
            occurrences.Add(name, found);
            FormulaName? misused = found.Find(use => use.Role != FormulaNameRole.Number && defined.ContainsKey(use.Name));
            if (misused is not null)
            {
                return new FormulaSheetResult(null, new FormulaSheetError(FormulaSheetErrorKind.NotANumber, name, misused, []));
            }
        }

        ImmutableArray<string>.Builder order = ImmutableArray.CreateBuilder<string>(given.Count);
        error = Order(given, defined, occurrences, order);
        return error is null
            ? new FormulaSheetResult(new FormulaSheet(defined, occurrences, order.MoveToImmutable()), null)
            : new FormulaSheetResult(null, error);
    }

    /// <summary>Gets the formula that defines a name, if a formula of the sheet does.</summary>
    /// <param name="name">The name.</param>
    /// <param name="formula">The formula, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when a formula of the sheet defines <paramref name="name"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    public bool TryGetFormula(string name, [NotNullWhen(true)] out FormulaNode? formula)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _formulas.TryGetValue(Normalized(name), out formula);
    }

    /// <summary>
    /// Returns the names the formula of a name uses, defined or not and in any role, each once, in the order they first
    /// appear in it.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The names; none for a name no formula defines, an input.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    public ImmutableArray<string> Uses(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _uses.GetValueOrDefault(Normalized(name), []);
    }

    /// <summary>
    /// Returns the names whose formulas use a name, an input or a name defined, in the order they are calculated: the
    /// formulas a change of its value reaches first.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The names; none for a name no formula uses.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    public ImmutableArray<string> UsedBy(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _usedBy.GetValueOrDefault(Normalized(name), []);
    }

    private static string Normalized(string name) => name.IsNormalized(NormalizationForm.FormC) ? name : name.Normalize(NormalizationForm.FormC);

    private static string NameOf(string? name, string parameter)
    {
        if (string.IsNullOrEmpty(name))
        {
            throw new ArgumentException("A formula of a sheet defines a name that is not empty.", parameter);
        }

        return Normalized(name);
    }

    // The names a formula uses, every time it uses them, in the order they are written.
    private static void Collect(FormulaNode node, List<FormulaName> found)
    {
        switch (node)
        {
            case FormulaName name:
                found.Add(name);
                break;
            case FormulaNegation negation:
                Collect(negation.Operand, found);
                break;
            case FormulaGroup group:
                Collect(group.Inner, found);
                break;
            case FormulaBinary binary:
                Collect(binary.Left, found);
                Collect(binary.Right, found);
                break;
            case FormulaCall call:
                foreach (FormulaNode argument in call.Arguments)
                {
                    Collect(argument, found);
                }

                break;
        }
    }

    // A depth-first search from each formula in the order given, a formula placed after those of the names it uses, taken
    // in the order they first appear in it. The path is kept on a list rather than the stack of calls, so that a chain of
    // any length is ordered; a name met again while on the path closes a cycle.
    private static FormulaSheetError? Order(
        List<string> given,
        Dictionary<string, FormulaNode> defined,
        Dictionary<string, List<FormulaName>> occurrences,
        ImmutableArray<string>.Builder order)
    {
        Dictionary<string, int> states = new(StringComparer.Ordinal);
        List<string> path = [];
        List<int> next = [];
        foreach (string start in given)
        {
            if (states.ContainsKey(start))
            {
                continue;
            }

            states.Add(start, OnPath);
            path.Add(start);
            next.Add(0);
            while (path.Count > 0)
            {
                int top = path.Count - 1;
                List<FormulaName> uses = occurrences[path[top]];
                if (next[top] == uses.Count)
                {
                    states[path[top]] = Placed;
                    order.Add(path[top]);
                    path.RemoveAt(top);
                    next.RemoveAt(top);
                    continue;
                }

                FormulaName use = uses[next[top]];
                next[top]++;
                int state = defined.ContainsKey(use.Name) ? states.GetValueOrDefault(use.Name) : Placed;
                if (state == OnPath)
                {
                    return new FormulaSheetError(FormulaSheetErrorKind.Cycle, path[top], use, [.. path.Skip(path.IndexOf(use.Name))]);
                }

                if (state == 0)
                {
                    states.Add(use.Name, OnPath);
                    path.Add(use.Name);
                    next.Add(0);
                }
            }
        }

        return null;
    }
}
