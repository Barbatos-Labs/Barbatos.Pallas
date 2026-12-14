// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using Barbatos.Pallas.Expressions;
using Barbatos.Pallas.Expressions.Tests.Support;
using CsCheck;

namespace Barbatos.Pallas.Engine.Tests;

/// <summary>
/// The evaluation of a formula (docs/FORMULAS.md §4): the precision rule of the line value by value, every error with its
/// kind and span, the two powers that differ from the line, the bindings, and the values written in place of names.
/// </summary>
public sealed class FormulaEvaluatorTests
{
    public static TheoryData<string, decimal> ExactResults => new()
    {
        { "0.1+0.2", 0.3m },
        { "h0^2", 0.1296m },
        { "M/(b*h0^2)", 60m / 0.028512m },
        { "sum(L)", 0.6m },
        { "sum(E)", 0m },
        { "2^10", 1024m },
        { "1.1^2", 1.21m },
        { "(-2)^3", -8m },
        { "(-2)^-2", 0.25m },
        { "(-0.5)^2", 0.25m },
        { "0^2", 0m },
        { "-h0^2", -0.1296m },
        { "abs(-2.5)", 2.5m },
        { "floor(2.7)", 2m },
        { "floor(-2.5)", -3m },
        { "ceil(2.1)", 3m },
        { "ceil(-2.5)", -2m },
        { "ceil(4)", 4m },
        { "min(3, 1, 2)", 1m },
        { "max(3, 1, 2)", 3m },
        { "2.5e-3", 0.0025m },
        { "1e6", 1_000_000m },
        { "1e-14", 0.00000000000001m },
        { "table(T, k)*2", 2.4m },
    };

    // A function on double gives 15 significant digits; π/2 and π are exact angles for the trigonometric functions.
    public static TheoryData<string, decimal> FifteenDigitResults => new()
    {
        { "sqrt(2)", 1.41421356237310m },
        { "2^0.5", 1.41421356237310m },
        { "sin(pi/6)", 0.5m },
        { "cos(pi/2)", 0m },
        { "sin(pi)", 0m },
        { "tan(pi/4)", 1m },
        { "acos(-1)", 3.14159265358979m },
        { "asin(1)", 1.57079632679490m },
        { "exp(0)", 1m },
        { "ln(1)", 0m },
        { "log(1000)", 3m },
        { "atan(1)*4", 3.141592653589792m },
    };

    public static TheoryData<string, FormulaErrorKind, int, int, string?> Errors => new()
    {
        { "M/0", FormulaErrorKind.DivisionByZero, 1, 1, null },
        { "M/(h0-h0)", FormulaErrorKind.DivisionByZero, 1, 1, null },
        { "0^-1", FormulaErrorKind.DivisionByZero, 1, 1, null },
        { "zero^-0.5", FormulaErrorKind.DivisionByZero, 4, 1, null },
        { "sqrt(-1)", FormulaErrorKind.OutOfDomain, 0, 8, null },
        { "ln(0)", FormulaErrorKind.OutOfDomain, 0, 5, null },
        { "log(-1)", FormulaErrorKind.OutOfDomain, 0, 7, null },
        { "asin(2)", FormulaErrorKind.OutOfDomain, 0, 7, null },
        { "acos(-1.5)", FormulaErrorKind.OutOfDomain, 0, 10, null },
        { "tan(pi/2)", FormulaErrorKind.OutOfDomain, 0, 9, null },
        { "(-8)^0.5", FormulaErrorKind.OutOfDomain, 4, 1, null },
        { "(-8)^(1/3)", FormulaErrorKind.OutOfDomain, 4, 1, null },
        { "exp(710)", FormulaErrorKind.OutOfRange, 0, 8, null },
        { "1e200*1e200", FormulaErrorKind.OutOfRange, 5, 1, null },
        { "-1e200*1e200", FormulaErrorKind.OutOfRange, 6, 1, null },
        { "10^400", FormulaErrorKind.OutOfRange, 2, 1, null },
        { "1e400", FormulaErrorKind.OutOfRange, 0, 5, null },
        { "2*1e401", FormulaErrorKind.OutOfRange, 2, 5, null },
        { "x+1", FormulaErrorKind.UnboundName, 0, 1, "x" },
        { "sum(M)", FormulaErrorKind.UnboundName, 4, 1, "M" },
        { "L+1", FormulaErrorKind.UnboundName, 0, 1, "L" },
        { "table(U, k)", FormulaErrorKind.UnboundName, 6, 1, "U" },
        { "table(T, j)", FormulaErrorKind.UnboundName, 9, 1, "j" },
        { "table(T, other)", FormulaErrorKind.MissingRow, 0, 15, "T" },
        { "x/0 + y", FormulaErrorKind.UnboundName, 0, 1, "x" },
        { "1/0 + y", FormulaErrorKind.DivisionByZero, 1, 1, null },
        { "y + 1/0", FormulaErrorKind.UnboundName, 0, 1, "y" },
        { "max(1, sqrt(-1), 1/0)", FormulaErrorKind.OutOfDomain, 7, 8, null },
    };

    [Theory]
    [MemberData(nameof(ExactResults))]
    public void ArithmeticOnDecimalInput_IsExact(string text, decimal expected)
    {
        Value value = Succeeded(text);

        value.Kind.Should().Be(ValueKind.DecimalReal);
        value.IsExact.Should().BeTrue();
        value.ToDecimal().Should().Be(expected);
    }

    [Theory]
    [MemberData(nameof(FifteenDigitResults))]
    public void AFunctionOnDouble_GivesFifteenSignificantDigits(string text, decimal expected)
    {
        Value value = Succeeded(text);

        value.Kind.Should().Be(ValueKind.DecimalReal);
        value.IsExact.Should().BeFalse();
        value.ToDecimal().Should().Be(expected);
    }

    [Theory]
    [InlineData("1e-20", 1e-20)]
    [InlineData("9.99e-15", 9.99e-15)]
    [InlineData("10^-20", 1e-20)]
    [InlineData("exp(709)", 8.218407461554972E+307)]
    [InlineData("123456789012345678901234567890", 1.2345678901234568E+29)]
    public void AValueBelow10ToTheMinus14OrBeyondDecimal_StaysDouble(string text, double expected)
    {
        Value value = Succeeded(text);

        value.Kind.Should().Be(ValueKind.DoubleReal);
        value.ToDouble().Should().Be(expected);
    }

    [Theory]
    [MemberData(nameof(Errors))]
    public void AnError_HasItsKind_TheSpanOfWhatFailed_AndItsNode(string text, FormulaErrorKind kind, int start, int length, string? name)
    {
        FormulaNode formula = FormulaParser.Parse(text).Root!;
        FormulaResult result = FormulaEvaluator.Evaluate(formula, Bindings());

        result.Succeeded.Should().BeFalse();
        FormulaError error = result.Error!.Value;
        (error.Kind, error.Span, error.Name).Should().Be((kind, new SourceSpan(start, length), name));
        FormulaTree.Nodes(formula).Should().Contain(error.Node, "the node is the part of the formula that failed");
        error.Span.Should().Be(error.Node is FormulaBinary binary ? binary.OperatorSpan : error.Node.Span, "the span is the node's, or its operator's");
    }

    [Theory]
    [InlineData("0^0")]
    [InlineData("zero^0")]
    [InlineData("negative^0")]
    [InlineData("pi^0")]
    [InlineData("(-8)^(2/2-1)")]
    public void AnythingToThePowerZero_IsOne_ZeroIncluded(string text)
    {
        Succeeded(text).ToDecimal().Should().Be(1m);
    }

    [Fact]
    public void ANegativeNumber_HasARealPowerForAWholeExponentOnly()
    {
        Succeeded("negative^3").ToDecimal().Should().Be(-125m);
        Succeeded("(-8)^(2/2)").ToDecimal().Should().Be(-8m, "2/2 is the whole exponent 1");
        Evaluate("(-8)^(1/3)").Error!.Value.Kind.Should().Be(FormulaErrorKind.OutOfDomain, "a formula takes no odd root of a negative number");
        Evaluate("negative^(2/a)").Error!.Value.Kind.Should().Be(FormulaErrorKind.OutOfDomain);
    }

    [Fact]
    public void MinAndMax_KeepTheFirstOfEqualValues()
    {
        // 1.0 and 1.00 are equal values of different scales: which one is returned shows which was kept.
        Succeeded("min(one, hundredth*100)").ToDecimal().ToString(System.Globalization.CultureInfo.InvariantCulture).Should().Be("1.0");
        Succeeded("max(hundredth*100, one)").ToDecimal().ToString(System.Globalization.CultureInfo.InvariantCulture).Should().Be("1.00");
    }

    [Fact]
    public void ACancellation_KeepsOnlyTheDigitsTheTwoValuesDoNotShare()
    {
        // The precision rule's trade-off (docs/FORMULAS.md §4): √(x²+1) is held to 15 significant digits, all of them
        // shared with x = 10⁷, so the difference is 0 where it is 4.99999999999999875×10⁻⁸. Written without the
        // difference, the same quantity keeps 15 digits.
        FormulaBindings bindings = new FormulaBindings().Number("x", 10_000_000m);

        Evaluate("sqrt(x^2+1)-x", bindings).Value.ToDecimal().Should().Be(0m);
        Evaluate("1/(sqrt(x^2+1)+x)", bindings).Value.ToDecimal().Should().Be(0.00000005m);
    }

    [Fact]
    public void ADoubleBound_IsHeldByThePrecisionRule()
    {
        FormulaBindings bindings = new FormulaBindings().Number("d", Value.FromDouble(0.1)).Number("tiny", Value.FromDouble(1e-20));

        Evaluate("d*3", bindings).Value.ToDecimal().Should().Be(0.3m, "0.1 is bound as 15 significant digits, not as the binary fraction");
        Evaluate("tiny*2", bindings).Value.ToDouble().Should().Be(2e-20);
    }

    [Fact]
    public void ANameIsFoundAfterNormalization_AndBindingItAgainReplacesIt()
    {
        FormulaBindings bindings = new();

        bindings.Number("é", 1m).Should().BeSameAs(bindings);
        bindings.Number("é", 2m);

        Evaluate("é + é", bindings).Value.ToDecimal().Should().Be(4m);
    }

    [Fact]
    public void ListsTablesAndKeys_AreBoundExactlyOrAsValues()
    {
        FormulaBindings bindings = new FormulaBindings()
            .List("L", [Value.FromDecimal(1.5m), Value.FromDouble(0.25)])
            .Table("T", [KeyValuePair.Create("corner", Value.FromDecimal(1.2m)), KeyValuePair.Create("edge", Value.One)])
            .Key("position", "edge");

        Evaluate("sum(L) + table(T, position)", bindings).Value.ToDecimal().Should().Be(2.75m);
        bindings.Key("position", "corner");
        Evaluate("table(T, position)", bindings).Value.ToDecimal().Should().Be(1.2m);
    }

    [Fact]
    public void Bindings_RefuseWhatIsNotANameOrARealNumber()
    {
        FormulaBindings bindings = new();
        Value complex = Value.FromComplex(new System.Numerics.Complex(1, 2));

        ((Action)(() => bindings.Number(null!, 1m))).Should().Throw<ArgumentNullException>().WithParameterName("name");
        ((Action)(() => bindings.Number("", 1m))).Should().Throw<ArgumentException>().WithParameterName("name");
        ((Action)(() => bindings.Number("z", complex))).Should().Throw<ArgumentException>().WithParameterName("value");
        ((Action)(() => bindings.List("L", (IEnumerable<decimal>)null!))).Should().Throw<ArgumentNullException>().WithParameterName("values");
        ((Action)(() => bindings.List("L", (IEnumerable<Value>)null!))).Should().Throw<ArgumentNullException>().WithParameterName("values");
        ((Action)(() => bindings.List("L", [Value.One, complex]))).Should().Throw<ArgumentException>().WithParameterName("values");
        ((Action)(() => bindings.Table("T", (IEnumerable<KeyValuePair<string, decimal>>)null!))).Should().Throw<ArgumentNullException>().WithParameterName("rows");
        ((Action)(() => bindings.Table("T", (IEnumerable<KeyValuePair<string, Value>>)null!))).Should().Throw<ArgumentNullException>().WithParameterName("rows");
        ((Action)(() => bindings.Table("T", [KeyValuePair.Create("a", 1m), KeyValuePair.Create("a", 2m)]))).Should().Throw<ArgumentException>().WithParameterName("rows");
        ((Action)(() => bindings.Table("T", [KeyValuePair.Create((string)null!, 1m)]))).Should().Throw<ArgumentException>().WithParameterName("rows");
        ((Action)(() => bindings.Table("T", [KeyValuePair.Create("a", complex)]))).Should().Throw<ArgumentException>().WithParameterName("rows");
        ((Action)(() => bindings.Key("k", null!))).Should().Throw<ArgumentNullException>().WithParameterName("key");
        ((Action)(() => bindings.Key(" ", "a"))).Should().NotThrow("a name is any text; the parser decides what a formula can name");
    }

    [Fact]
    public void Evaluate_RefusesNull()
    {
        FormulaNode formula = FormulaParser.Parse("1").Root!;

        ((Action)(() => FormulaEvaluator.Evaluate(null!, new FormulaBindings()))).Should().Throw<ArgumentNullException>().WithParameterName("formula");
        ((Action)(() => FormulaEvaluator.Evaluate(formula, null!))).Should().Throw<ArgumentNullException>().WithParameterName("bindings");
    }

    [Fact]
    public void AValueNotation_WritesTheBoundValuesInANumberFormat()
    {
        FormulaBindings bindings = Bindings().Number("a", -5m);
        FormulaValueNotation norm = new(bindings, NumberFormat.Norm1);
        FormulaValueNotation fix = new(bindings, NumberFormat.Fix(2));

        Written("M/(b*h0^2)", norm).Should().Be("60 / (0.22 × 0.36²)");
        Written("M/(b*h0^2)", fix).Should().Be("60.00 / (0.22 × 0.36²)");
        Written("10-a", norm).Should().Be("10 − (−5)");
        Written("max(a, M)", fix).Should().Be("max(−5.00, 60.00)");
        Written("sum(L) + sum(E)", norm).Should().Be("(0.1 + 0.2 + 0.3) + 0");
        Written("table(T, k) * q", norm).Should().Be("1.2 × q", "a name not bound is written as its symbol");
    }

    [Fact]
    public void AValueNotation_GivesAFormatTheNameOfEachValue_AndReadsNamesAsItsNotationSays()
    {
        FormulaBindings bindings = Bindings();
        FormulaValueNotation notation = new(bindings, (name, value) => value.ToDecimal().ToString(System.Globalization.CultureInfo.InvariantCulture) + "·" + name, new Comma());

        Written("max(M, table(T, k)) + sum(L) + q + 1.5", notation).Should().Be("max(60·M; 1.2·T) + (0.1·L + 0.2·L + 0.3·L) + q̃ + 1,5");
        notation.ArgumentSeparator.Should().Be("; ");
        notation.Table(Name("U"), Name("k")).Should().Be("U{k}");
        notation.DrawnSymbol(Name("h0")).Should().Equal(new FormulaSymbolPart("h", IsSubscript: false), new FormulaSymbolPart("0", IsSubscript: true));
        notation.DrawnSymbol(Name("q")).Should().BeNull();
    }

    [Fact]
    public void AValueNotation_HasNoValueForWhatIsNotBound()
    {
        FormulaValueNotation notation = new(Bindings(), NumberFormat.Norm1);

        notation.ValueOf(Name("q")).Should().BeNull();
        notation.ValuesOf(Name("Q")).Should().BeNull();
        notation.RowOf(Name("U"), Name("k")).Should().BeNull();
        notation.RowOf(Name("T"), Name("j")).Should().BeNull();
        notation.RowOf(Name("T"), Name("other")).Should().BeNull();
        notation.RowOf(Name("T"), Name("k"))!.Text.Should().Be("1.2");
        notation.ValueOf(Name("M"))!.IsNegative.Should().BeFalse();
    }

    [Fact]
    public void AValueNotation_RefusesNull()
    {
        FormulaBindings bindings = new();
        FormulaValueNotation notation = new(bindings, NumberFormat.Norm1);

        ((Action)(() => _ = new FormulaValueNotation(null!, NumberFormat.Norm1))).Should().Throw<ArgumentNullException>().WithParameterName("bindings");
        ((Action)(() => _ = new FormulaValueNotation(bindings, (Func<string, Value, string>)null!))).Should().Throw<ArgumentNullException>().WithParameterName("format");
        ((Action)(() => notation.ValueOf(null!))).Should().Throw<ArgumentNullException>().WithParameterName("name");
        ((Action)(() => notation.ValuesOf(null!))).Should().Throw<ArgumentNullException>().WithParameterName("list");
        ((Action)(() => notation.RowOf(null!, Name("k")))).Should().Throw<ArgumentNullException>().WithParameterName("table");
        ((Action)(() => notation.RowOf(Name("T"), null!))).Should().Throw<ArgumentNullException>().WithParameterName("key");
    }

    [Fact]
    public void EvaluatingAgain_AllocatesNothing_OnceTheWrittenNumbersAreRead()
    {
        // A formula is calculated for every element of a model. A context per evaluation and each written number read
        // from its text every time cost 208 to 840 bytes and up to half the time of an evaluation (11 Dec 2026).
        FormulaNode formula = FormulaParser.Parse("0.5 * M * b * h0 * (1 + 0.15 * a / h0) + max(M/500, a/20, 15) - abs(-2.5e-3) + sum(L) * table(T, k)").Root!;
        FormulaBindings bindings = Bindings();
        FormulaResult first = FormulaEvaluator.Evaluate(formula, bindings);

        long before = GC.GetAllocatedBytesForCurrentThread();
        FormulaResult again = FormulaEvaluator.Evaluate(formula, bindings);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        allocated.Should().Be(0);
        again.Should().Be(first);
        again.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void APowerOfALargeDecimal_IsMultipliedOut_WithNoSquareBeyondDecimal()
    {
        // A whole power was multiplied out with one square more than it needed, which overflowed decimal for a moment
        // in N·mm: an exception caught, and fifteen times the time of x×x (11 Dec 2026). The product was right all along.
        FormulaNode formula = FormulaParser.Parse("(M*1e6)^2 + (M*1e6)^3").Root!;
        FormulaBindings bindings = Bindings();
        FormulaEvaluator.Evaluate(formula, bindings);

        long before = GC.GetAllocatedBytesForCurrentThread();
        FormulaResult result = FormulaEvaluator.Evaluate(formula, bindings);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        allocated.Should().Be(0);
        result.Value.Kind.Should().Be(ValueKind.DecimalReal);
        result.Value.ToDecimal().Should().Be(216_000_003_600_000_000_000_000m);
    }

    [Fact]
    public void EvaluationsOnManyThreadsAtOnce_GiveWhatOneThreadGives()
    {
        // The threads read the written numbers of new trees at once, and share the one context of every evaluation.
        string[] texts = ["M/(b*h0^2)", "1 - sqrt(1 - 2*hundredth)", "max(M/500, a/20, 15)", "sum(L) * 0.5 + 1e-3", "sin(pi/6) + 0.25", "2^0.5 * 1.1"];
        FormulaNode[] formulas = [.. texts.Select(text => FormulaParser.Parse(text).Root!)];
        FormulaBindings bindings = Bindings();
        FormulaResult[][] results = new FormulaResult[64][];

        Parallel.For(0, results.Length, index => results[index] = [.. formulas.Select(formula => FormulaEvaluator.Evaluate(formula, bindings))]);
        FormulaResult[] alone = [.. texts.Select(text => FormulaEvaluator.Evaluate(FormulaParser.Parse(text).Root!, bindings))];

        results.Should().AllSatisfy(row => row.Should().Equal(alone));
        alone.Should().AllSatisfy(result => result.Succeeded.Should().BeTrue());
    }

    [Fact]
    public void EveryFormula_GivesAValueOrAnErrorWithinItsText_AndTheSameOneTwice()
    {
        Gen<decimal> number = Gen.Select(Gen.Int[-100_000, 100_000], Gen.Int[0, 4], (units, scale) => new decimal(Math.Abs(units), 0, 0, units < 0, (byte)scale));

        Gen.Select(FormulaTexts.Formula, number.Array[FormulaTexts.Names.Length], number.Array[0, 4]).Sample((text, values, list) =>
        {
            FormulaBindings bindings = new FormulaBindings()
                .List("L", list)
                .List("Δs", [.. list, 1m])
                .Table("T", [KeyValuePair.Create("k", 1.5m)])
                .Table("Cover", [KeyValuePair.Create("XS1", 25m), KeyValuePair.Create("XC2", 30m)])
                .Key("k", "k")
                .Key("exposure", "XC2");
            for (int index = 0; index < values.Length; index++)
            {
                bindings.Number(FormulaTexts.Names[index], values[index]);
            }

            FormulaParseResult parsed = FormulaParser.Parse(text);
            FormulaResult result = FormulaEvaluator.Evaluate(parsed.Root!, bindings);
            bool consistent = result.Succeeded
                ? result.Value.IsReal
                : result.Error!.Value.Span.End <= parsed.Text.Length && (result.Error.Value.Name is null) == (result.Error.Value.Kind is not (FormulaErrorKind.UnboundName or FormulaErrorKind.MissingRow));
            return consistent
                && FormulaEvaluator.Evaluate(parsed.Root!, bindings) == result
                && FormulaPrinter.PrintMath(parsed.Root!, new FormulaValueNotation(bindings, NumberFormat.Norm1)).Length > 0;
        }, iter: 1_000, print: sample => $"\"{sample.Item1}\"");
    }

    private static FormulaBindings Bindings() => new FormulaBindings()
        .Number("M", 60m).Number("b", 0.22m).Number("h0", 0.36m).Number("pi", Value.Pi)
        .Number("zero", 0m).Number("negative", -5m).Number("a", 3m).Number("one", 1.0m).Number("hundredth", 0.01m)
        .List("L", [0.1m, 0.2m, 0.3m]).List("E", Array.Empty<decimal>())
        .Table("T", [KeyValuePair.Create("k", 1.2m)]).Key("k", "k").Key("other", "absent");

    private static FormulaResult Evaluate(string text, FormulaBindings? bindings = null)
    {
        FormulaParseResult parsed = FormulaParser.Parse(text);
        parsed.Succeeded.Should().BeTrue(text + " reads");
        return FormulaEvaluator.Evaluate(parsed.Root!, bindings ?? Bindings());
    }

    private static Value Succeeded(string text)
    {
        FormulaResult result = Evaluate(text);
        result.Error.Should().BeNull();
        result.Succeeded.Should().BeTrue();
        return result.Value;
    }

    private static string Written(string text, FormulaNotation notation) => FormulaPrinter.PrintMath(FormulaParser.Parse(text).Root!, notation);

    private static FormulaName Name(string name) => (FormulaName)FormulaParser.Parse(name).Root!;

    /// <summary>A notation with a decimal comma, "; " between arguments, a tilde over q and braces around a key.</summary>
    private sealed class Comma : FormulaNotation
    {
        public override string ArgumentSeparator => "; ";

        public override string Symbol(FormulaName name) => name.Name == "q" ? "q̃" : base.Symbol(name);

        public override IReadOnlyList<FormulaSymbolPart>? DrawnSymbol(FormulaName name) =>
            name.Name == "h0" ? [new("h", IsSubscript: false), new("0", IsSubscript: true)] : base.DrawnSymbol(name);

        public override string Table(FormulaName table, FormulaName key) => table.Name + "{" + key.Name + "}";

        public override string Number(FormulaNumber number) => number.Significand.Replace('.', ',');
    }
}
