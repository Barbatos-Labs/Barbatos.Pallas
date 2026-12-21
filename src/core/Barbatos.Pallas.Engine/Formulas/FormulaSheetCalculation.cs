// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Frozen;
using System.Collections.Immutable;
using Barbatos.Pallas.Expressions;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// A sheet of formulas calculated with the values of its inputs (<see cref="FormulaEvaluator.Calculate(FormulaSheet, FormulaBindings)"/>):
/// the result of each formula, and the names whose values changed since the calculation before.
/// </summary>
/// <remarks>
/// <para>
/// The formulas are calculated in the order of the sheet, each by <see cref="FormulaEvaluator.Evaluate"/> with the inputs
/// and the values of the formulas before it. A value passes from one formula to the next as the engine holds it, never
/// printed, rounded or turned into a <see cref="double"/> on the way, so a chain is as precise as one formula:
/// <c>am</c>, exact in <see cref="decimal"/>, enters <c>xi = 1 - sqrt(1 - 2*am)</c> exact. A formula that fails is its
/// own result, the formulas that use its name fail with <see cref="FormulaErrorKind.UncalculatedName"/> at that use,
/// and the others are calculated: one rule out of its domain leaves the rest of the sheet to check.
/// </para>
/// <para>
/// A name the sheet defines is the value of its formula, never an input: one bound in the inputs is not read. A
/// calculation is immutable and safe to share between threads; <see cref="Recalculate"/> makes the next one, and says
/// which names it changed.
/// </para>
/// </remarks>
public sealed class FormulaSheetCalculation
{
    private readonly FormulaBindings _values;
    private readonly Dictionary<string, FormulaResult> _results;

    private FormulaSheetCalculation(
        FormulaSheet sheet,
        ImmutableArray<string> names,
        FormulaBindings values,
        Dictionary<string, FormulaResult> results,
        ImmutableArray<string> changed)
    {
        Sheet = sheet;
        Names = names;
        _values = values;
        _results = results;
        Changed = changed;
    }

    /// <summary>Gets the sheet.</summary>
    public FormulaSheet Sheet { get; }

    /// <summary>
    /// Gets the names calculated, in the order of the sheet: all it defines, or those asked for and the names their
    /// formulas need.
    /// </summary>
    public ImmutableArray<string> Names { get; }

    /// <summary>
    /// Gets the names whose values are not those of the calculation before, inputs first and then the names calculated,
    /// in the order of the sheet; on a first calculation, every input the formulas use and every name calculated.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What a view tells its bindings of: a name is in it when its value, or its error, differs from the one before. A
    /// formula printed with its values is drawn again when its name or one it uses (<see cref="FormulaSheet.Uses"/>) is.
    /// </para>
    /// <para>
    /// Values are compared as the engine holds them, not only as numbers: 1.0 and 1.00 differ, since they print apart, and
    /// so do two equal numbers of which one carries an exact form, √2, that later operations calculate through. An input
    /// bound again to the same value is no change.
    /// </para>
    /// </remarks>
    public ImmutableArray<string> Changed { get; }

    /// <summary>Returns the result of the formula of a name calculated.</summary>
    /// <param name="name">A name of <see cref="Names"/>.</param>
    /// <returns>The value of its formula, or why there is none.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty, or not a name calculated.</exception>
    public FormulaResult ResultOf(string name) => TryGetResult(name, out FormulaResult result)
        ? result
        : throw new ArgumentException($"\"{name}\" is not a name this calculation calculated.", nameof(name));

    /// <summary>Gets the result of the formula of a name, if it was calculated.</summary>
    /// <param name="name">The name.</param>
    /// <param name="result">The value of its formula, or why there is none; <see langword="default"/> when it was not calculated.</param>
    /// <returns><see langword="true"/> when <paramref name="name"/> is a name of <see cref="Names"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty.</exception>
    public bool TryGetResult(string name, out FormulaResult result) => _results.TryGetValue(FormulaBindings.NameOf(name), out result);

    /// <summary>
    /// Returns the values of the calculation as bindings: the inputs, and the value of every formula that gave one bound
    /// to its name.
    /// </summary>
    /// <returns>New bindings, which the caller may change.</returns>
    /// <remarks>
    /// What prints a formula of the sheet with its values (<see cref="FormulaValueNotation"/>) and traces its steps
    /// (<see cref="FormulaEvaluator.Trace"/>): the formula sees the values it was calculated with.
    /// </remarks>
    public FormulaBindings ToBindings() => _values.Copy();

    /// <summary>Calculates the same names again with other inputs, and tells which values changed.</summary>
    /// <param name="inputs">The values of the inputs, all of them as for a first calculation, not only those that changed.</param>
    /// <returns>The calculation, with <see cref="Changed"/> the names whose values differ from this one's.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="inputs"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// Every formula is calculated again. A sheet of three formulas takes about 10 µs and one of a hundred about 0.13 ms
    /// (docs/ARCHITECTURE.md §9), a quarter more than the same formulas evaluated one by one, so a calculation that skipped
    /// the formulas whose inputs did not change would save less than a frame and add a way to be wrong. What a view needs
    /// is <see cref="Changed"/>, which spares it drawing again what did not change.
    /// </remarks>
    public FormulaSheetCalculation Recalculate(FormulaBindings inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        return Calculate(Sheet, Names, inputs, this);
    }

    /// <summary>Calculates the names given, in the order of the sheet, and what changed since the calculation before, if any.</summary>
    internal static FormulaSheetCalculation Calculate(FormulaSheet sheet, ImmutableArray<string> names, FormulaBindings given, FormulaSheetCalculation? before)
    {
        // The inputs given, a name the sheet defines aside, and the value of each formula once it is calculated: an input is
        // never bound to a name the sheet defines, so the values of a calculation hold the inputs it was given.
        FormulaBindings values = given.Copy();
        foreach (string name in sheet.Names)
        {
            values.Unbind(name);
        }

        HashSet<string> used = new(StringComparer.Ordinal);
        foreach (string name in names)
        {
            used.UnionWith(sheet.Uses(name));
        }

        HashSet<string> changed = new(names.Length + used.Count, StringComparer.Ordinal);
        ImmutableArray<string>.Builder changes = ImmutableArray.CreateBuilder<string>(names.Length + used.Count);
        void Change(string name)
        {
            if (changed.Add(name))
            {
                changes.Add(name);
            }
        }

        // The inputs the formulas use, each in the roles the sheet uses it in; on a first calculation, all of them.
        void Compare(ImmutableArray<string> role, Func<FormulaBindings, FormulaBindings, string, bool> same)
        {
            foreach (string name in role)
            {
                if (used.Contains(name) && (before is null || !same(before._values, values, name)))
                {
                    Change(name);
                }
            }
        }

        Compare(sheet.Inputs, SameNumber);
        Compare(sheet.Lists, SameList);
        Compare(sheet.Tables, SameTable);
        Compare(sheet.Keys, SameKey);

        Dictionary<string, FormulaResult> results = new(names.Length, StringComparer.Ordinal);
        foreach (string name in names)
        {
            FormulaResult result = Evaluate(sheet, name, values);
            if (before is null || !Same(before._results[name], result))
            {
                Change(name);
            }

            results.Add(name, result);
            if (result.Succeeded)
            {
                values.Number(name, result.Value);
            }
        }

        return new FormulaSheetCalculation(sheet, names, values, results, changes.ToImmutable());
    }

    // A name the sheet defines is bound only to the value of its formula, so one that is not bound gave none.
    private static FormulaResult Evaluate(FormulaSheet sheet, string name, FormulaBindings values)
    {
        FormulaResult result = new FormulaComputation(values).Evaluate(sheet[name]);
        FormulaError? error = result.Error;
        return error is { Kind: FormulaErrorKind.UnboundName } && sheet.TryGetFormula(error.Value.Name!, out _)
            ? FormulaResult.Failure(FormulaErrorKind.UncalculatedName, error.Value.Node, error.Value.Span, error.Value.Name)
            : result;
    }

    // Equal as the engine holds them: a decimal with its scale, since 1.0 and 1.00 print apart, and with the exact form
    // later operations calculate through, which Value.Equals compares neither of.
    private static bool Same(Value first, Value second) =>
        first.Equals(second)
        && (first.Kind != ValueKind.DecimalReal || first.ToDecimal().Scale == second.ToDecimal().Scale)
        && ExactForm.Same(first.Form, second.Form);

    private static bool Same(FormulaResult first, FormulaResult second) =>
        first.Succeeded ? second.Succeeded && Same(first.Value, second.Value) : first.Error == second.Error;

    private static bool SameNumber(FormulaBindings before, FormulaBindings after, string name)
    {
        bool had = before.TryGetNumber(name, out Value old);
        bool has = after.TryGetNumber(name, out Value now);
        return had == has && Same(old, now);
    }

    private static bool SameList(FormulaBindings before, FormulaBindings after, string name)
    {
        bool had = before.TryGetList(name, out ImmutableArray<Value> old);
        bool has = after.TryGetList(name, out ImmutableArray<Value> now);
        if (!had || !has)
        {
            return had == has;
        }

        if (old.Length != now.Length)
        {
            return false;
        }

        for (int index = 0; index < old.Length; index++)
        {
            if (!Same(old[index], now[index]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool SameTable(FormulaBindings before, FormulaBindings after, string name)
    {
        before.TryGetTable(name, out FrozenDictionary<string, Value>? old);
        after.TryGetTable(name, out FrozenDictionary<string, Value>? now);
        if (old is null || now is null)
        {
            return old is null && now is null;
        }

        if (old.Count != now.Count)
        {
            return false;
        }

        foreach (KeyValuePair<string, Value> row in old)
        {
            bool found = now.TryGetValue(row.Key, out Value value);
            if (!found || !Same(row.Value, value))
            {
                return false;
            }
        }

        return true;
    }

    // A key is text: none, or the same characters.
    private static bool SameKey(FormulaBindings before, FormulaBindings after, string name)
    {
        before.TryGetKey(name, out string? old);
        after.TryGetKey(name, out string? now);
        return string.Equals(old, now, StringComparison.Ordinal);
    }
}
