// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Barbatos.Pallas.Engine;

/// <summary>
/// The values a formula is evaluated with: numbers, lists that <c>sum</c> adds up, and the tables and keys that
/// <c>table</c> reads a row of.
/// </summary>
/// <remarks>
/// <para>
/// Every value is a real number. A <see cref="decimal"/> is bound exactly; a <see cref="double"/> is bound as a
/// <see cref="Value"/> made by <see cref="Value.FromDouble"/>, which applies the precision rule (docs/PRECISION.md §3)
/// where everyone reading the code can see it.
/// </para>
/// <para>
/// A name is found as the parser reads it: case-sensitive, after Unicode normalization form C. Binding a name again
/// replaces what it was bound to, so the result of one formula can be bound for the next. Bindings may be read by any
/// number of evaluations at once, but not while they change.
/// </para>
/// </remarks>
public sealed class FormulaBindings
{
    private readonly Dictionary<string, Value> _numbers = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ImmutableArray<Value>> _lists = new(StringComparer.Ordinal);
    private readonly Dictionary<string, FrozenDictionary<string, Value>> _tables = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _keys = new(StringComparer.Ordinal);

    /// <summary>Binds a name to a number.</summary>
    /// <param name="name">The name.</param>
    /// <param name="value">A real number.</param>
    /// <returns>These bindings.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty, or <paramref name="value"/> is not a real number.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    public FormulaBindings Number(string name, Value value)
    {
        string bound = NameOf(name);
        _numbers[bound] = Real(value, nameof(value));
        return this;
    }

    /// <summary>Binds a name to a number, exactly.</summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The number.</param>
    /// <returns>These bindings.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    public FormulaBindings Number(string name, decimal value) => Number(name, Value.FromDecimal(value));

    /// <summary>Binds a name to a list of numbers, for <c>sum</c>.</summary>
    /// <param name="name">The name.</param>
    /// <param name="values">Real numbers; none, for a sum of 0.</param>
    /// <returns>These bindings.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty, or a value is not a real number.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="values"/> is <see langword="null"/>.</exception>
    public FormulaBindings List(string name, IEnumerable<Value> values)
    {
        string bound = NameOf(name);
        ArgumentNullException.ThrowIfNull(values);
        ImmutableArray<Value>.Builder list = ImmutableArray.CreateBuilder<Value>();
        foreach (Value value in values)
        {
            list.Add(Real(value, nameof(values)));
        }

        _lists[bound] = list.ToImmutable();
        return this;
    }

    /// <summary>Binds a name to a list of numbers, exactly, for <c>sum</c>.</summary>
    /// <param name="name">The name.</param>
    /// <param name="values">The numbers; none, for a sum of 0.</param>
    /// <returns>These bindings.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="values"/> is <see langword="null"/>.</exception>
    public FormulaBindings List(string name, IEnumerable<decimal> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return List(name, values.Select(Value.FromDecimal));
    }

    /// <summary>Binds a name to a table of numbers by key, for <c>table</c>.</summary>
    /// <param name="name">The name.</param>
    /// <param name="rows">The rows: each key once, compared as ordinal text, with a real number.</param>
    /// <returns>These bindings.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is empty, a key is <see langword="null"/> or given twice, or a value is not a real number.
    /// </exception>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="rows"/> is <see langword="null"/>.</exception>
    public FormulaBindings Table(string name, IEnumerable<KeyValuePair<string, Value>> rows)
    {
        string bound = NameOf(name);
        ArgumentNullException.ThrowIfNull(rows);
        Dictionary<string, Value> table = new(StringComparer.Ordinal);
        foreach (KeyValuePair<string, Value> row in rows)
        {
            if (row.Key is null || !table.TryAdd(row.Key, Real(row.Value, nameof(rows))))
            {
                throw new ArgumentException($"A row of table \"{bound}\" has no key, or the key of another row.", nameof(rows));
            }
        }

        _tables[bound] = table.ToFrozenDictionary(StringComparer.Ordinal);
        return this;
    }

    /// <summary>Binds a name to a table of numbers by key, exactly, for <c>table</c>.</summary>
    /// <param name="name">The name.</param>
    /// <param name="rows">The rows: each key once, compared as ordinal text, with a number.</param>
    /// <returns>These bindings.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty, or a key is <see langword="null"/> or given twice.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="rows"/> is <see langword="null"/>.</exception>
    public FormulaBindings Table(string name, IEnumerable<KeyValuePair<string, decimal>> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return Table(name, rows.Select(row => KeyValuePair.Create(row.Key, Value.FromDecimal(row.Value))));
    }

    /// <summary>Binds a name to a key, the text that picks the row of a table: the position of a column, a class of exposure.</summary>
    /// <param name="name">The name.</param>
    /// <param name="key">The text, compared with the keys of the table as ordinal text.</param>
    /// <returns>These bindings.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="key"/> is <see langword="null"/>.</exception>
    public FormulaBindings Key(string name, string key)
    {
        string bound = NameOf(name);
        ArgumentNullException.ThrowIfNull(key);
        _keys[bound] = key;
        return this;
    }

    /// <summary>A copy of these bindings, to which a sheet binds what it calculates without touching the ones it was given.</summary>
    internal FormulaBindings Copy()
    {
        FormulaBindings copy = new();
        foreach (KeyValuePair<string, Value> number in _numbers)
        {
            copy._numbers.Add(number.Key, number.Value);
        }

        foreach (KeyValuePair<string, ImmutableArray<Value>> list in _lists)
        {
            copy._lists.Add(list.Key, list.Value);
        }

        foreach (KeyValuePair<string, FrozenDictionary<string, Value>> table in _tables)
        {
            copy._tables.Add(table.Key, table.Value);
        }

        foreach (KeyValuePair<string, string> key in _keys)
        {
            copy._keys.Add(key.Key, key.Value);
        }

        return copy;
    }

    /// <summary>Unbinds a number: a name a sheet defines is the value of its formula, never one given.</summary>
    internal void Unbind(string name) => _numbers.Remove(name);

    internal bool TryGetNumber(string name, out Value value) => _numbers.TryGetValue(name, out value);

    internal bool TryGetList(string name, out ImmutableArray<Value> values) => _lists.TryGetValue(name, out values);

    internal bool TryGetTable(string name, [NotNullWhen(true)] out FrozenDictionary<string, Value>? rows) => _tables.TryGetValue(name, out rows);

    internal bool TryGetKey(string name, [NotNullWhen(true)] out string? key) => _keys.TryGetValue(name, out key);

    internal static string NameOf(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return name.IsNormalized(NormalizationForm.FormC) ? name : name.Normalize(NormalizationForm.FormC);
    }

    private static Value Real(Value value, string parameter) =>
        value.IsReal ? value : throw new ArgumentException($"A formula is evaluated with real numbers, not a {value.Kind} value.", parameter);
}
