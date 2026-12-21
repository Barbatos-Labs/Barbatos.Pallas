// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// A function a formula may call: its name, how many arguments it takes and what each of them must be.
/// </summary>
/// <remarks>
/// <para>
/// The set is closed: the engine evaluates every one of these functions, and a <see cref="FormulaSyntax"/> chooses
/// which of them a text may call. The names are lower case, as spreadsheets and programming languages write them.
/// <c>log</c> is the common logarithm, base 10, as on the calculator and in design codes, and <c>ln</c> the natural
/// one. The angles of <c>sin</c>, <c>cos</c> and <c>tan</c>, and the results of <c>asin</c>, <c>acos</c> and
/// <c>atan</c>, are in radians, as in every programming language: a formula has no angle setting to depend on.
/// </para>
/// <para>
/// <c>sum</c> and <c>table</c> take names rather than expressions: <c>sum(L)</c> adds up the list bound to <c>L</c>, and
/// <c>table(T, k)</c> is the row of the table bound to <c>T</c> whose key is the text bound to <c>k</c>.
/// </para>
/// </remarks>
public sealed class FormulaFunction
{
    private FormulaFunction(string name)
    {
        Name = name;
    }

    /// <summary>Gets <c>abs(x)</c>, the absolute value, printed <c>|x|</c>.</summary>
    public static FormulaFunction Abs { get; } = new("abs");

    /// <summary>Gets <c>sqrt(x)</c>, the square root, printed <c>√(x)</c>.</summary>
    public static FormulaFunction Sqrt { get; } = new("sqrt");

    /// <summary>Gets <c>min(a, b, …)</c>, the least of two or more numbers.</summary>
    public static FormulaFunction Min { get; } = new("min");

    /// <summary>Gets <c>max(a, b, …)</c>, the greatest of two or more numbers.</summary>
    public static FormulaFunction Max { get; } = new("max");

    /// <summary>Gets <c>floor(x)</c>, the greatest integer not above x.</summary>
    public static FormulaFunction Floor { get; } = new("floor");

    /// <summary>Gets <c>ceil(x)</c>, the least integer not below x.</summary>
    public static FormulaFunction Ceiling { get; } = new("ceil");

    /// <summary>Gets <c>sum(L)</c>, the sum of the list bound to <c>L</c>, printed <c>Σ L</c>.</summary>
    public static FormulaFunction Sum { get; } = new("sum");

    /// <summary>Gets <c>table(T, k)</c>, the row of the table bound to <c>T</c> whose key is the text bound to <c>k</c>.</summary>
    public static FormulaFunction Table { get; } = new("table");

    /// <summary>Gets <c>exp(x)</c>, e raised to x.</summary>
    public static FormulaFunction Exp { get; } = new("exp");

    /// <summary>Gets <c>ln(x)</c>, the natural logarithm.</summary>
    public static FormulaFunction Ln { get; } = new("ln");

    /// <summary>Gets <c>log(x)</c>, the common logarithm, base 10.</summary>
    public static FormulaFunction Log { get; } = new("log");

    /// <summary>Gets <c>sin(x)</c>, the sine of an angle in radians.</summary>
    public static FormulaFunction Sin { get; } = new("sin");

    /// <summary>Gets <c>cos(x)</c>, the cosine of an angle in radians.</summary>
    public static FormulaFunction Cos { get; } = new("cos");

    /// <summary>Gets <c>tan(x)</c>, the tangent of an angle in radians.</summary>
    public static FormulaFunction Tan { get; } = new("tan");

    /// <summary>Gets <c>asin(x)</c>, the arcsine, in radians.</summary>
    public static FormulaFunction Asin { get; } = new("asin");

    /// <summary>Gets <c>acos(x)</c>, the arccosine, in radians.</summary>
    public static FormulaFunction Acos { get; } = new("acos");

    /// <summary>Gets <c>atan(x)</c>, the arctangent, in radians.</summary>
    public static FormulaFunction Atan { get; } = new("atan");

    /// <summary>Gets the name a formula calls the function by.</summary>
    public string Name { get; }

    /// <summary>Gets the fewest arguments the function takes: two for <c>min</c>, <c>max</c> and <c>table</c>, one otherwise.</summary>
    public int MinimumArguments => Name switch
    {
        "min" or "max" or "table" => 2,
        _ => 1,
    };

    /// <summary>Gets the most arguments the function takes: <see cref="int.MaxValue"/>, no limit, for <c>min</c> and <c>max</c>.</summary>
    public int MaximumArguments => Name switch
    {
        "min" or "max" => int.MaxValue,
        "table" => 2,
        _ => 1,
    };

    /// <summary>Returns what the argument at an index must be: a number, or the name of a list, a table or a key.</summary>
    /// <param name="index">The index of the argument, from 0; past the last parameter, the last one's role.</param>
    /// <returns>The role of the argument.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is negative.</exception>
    public FormulaNameRole ArgumentRole(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        return Name switch
        {
            "sum" => FormulaNameRole.List,
            "table" => index == 0 ? FormulaNameRole.Table : FormulaNameRole.Key,
            _ => FormulaNameRole.Number,
        };
    }

    /// <summary>Returns the name of the function.</summary>
    /// <returns>The name.</returns>
    public override string ToString() => Name;
}
