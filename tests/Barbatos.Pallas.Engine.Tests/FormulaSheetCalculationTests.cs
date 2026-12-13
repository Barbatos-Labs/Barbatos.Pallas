// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Globalization;
using Barbatos.Pallas.Expressions;
using CsCheck;

namespace Barbatos.Pallas.Engine.Tests;

/// <summary>
/// A sheet of formulas calculated (docs/FORMULAS.md §7): a chain as precise as one formula, a failure that reaches the
/// formulas using its name and no others, the names asked for, the names a new calculation changes, the values printed and
/// traced as they were calculated, and the calculation over generated sheets.
/// </summary>
public sealed class FormulaSheetCalculationTests
{
    [Fact]
    public void AChain_IsAsPreciseAsOneFormula_EachValuePassedAsTheEngineHoldsIt()
    {
        FormulaSheet sheet = Sheet(("am", "M/(Rb*b*h0^2)"), ("xi", "1 - sqrt(1 - 2*am)"), ("As", "xi*Rb*b*h0/Rs"));
        FormulaBindings inputs = Section();

        FormulaSheetCalculation calculation = FormulaEvaluator.Calculate(sheet, inputs);

        calculation.Sheet.Should().BeSameAs(sheet);
        calculation.Names.Should().Equal("am", "xi", "As");
        calculation.ResultOf("am").Should().Be(Evaluate("M/(Rb*b*h0^2)", inputs));
        calculation.ResultOf("xi").Should().Be(Evaluate("1 - sqrt(1 - 2*(M/(Rb*b*h0^2)))", inputs));
        calculation.ResultOf("As").Should().Be(Evaluate("(1 - sqrt(1 - 2*(M/(Rb*b*h0^2))))*Rb*b*h0/Rs", inputs), "no value went through text");
        calculation.ResultOf("am").Value.ToDecimal().Should().Be(150_000_000m / 413_424_000m, "a quotient keeps every digit of a decimal");

        FormulaSheetCalculation sum = FormulaEvaluator.Calculate(Sheet(("c", "a + b"), ("d", "c*3")), new FormulaBindings().Number("a", 0.1m).Number("b", 0.2m));
        sum.ResultOf("d").Value.ToDecimal().Should().Be(0.9m, "0.1 + 0.2 is 0.3 in decimal, never 0.30000000000000004");
    }

    [Fact]
    public void AFormulaThatFails_IsItsOwnError_TheFormulasUsingItsNameFailThere_AndTheOthersAreCalculated()
    {
        FormulaSheet sheet = Sheet(("r", "sqrt(a)"), ("s", "2 + r"), ("t", "s*s + r"), ("u", "a*2"));

        FormulaSheetCalculation calculation = FormulaEvaluator.Calculate(sheet, new FormulaBindings().Number("a", -1m));

        FormulaError root = calculation.ResultOf("r").Error!.Value;
        (root.Kind, root.Span).Should().Be((FormulaErrorKind.OutOfDomain, new SourceSpan(0, 7)));
        FormulaError use = calculation.ResultOf("s").Error!.Value;
        use.Should().Be(new FormulaError(FormulaErrorKind.UncalculatedName, ((FormulaBinary)sheet["s"]).Right, new SourceSpan(4, 1), "r"));
        FormulaError first = calculation.ResultOf("t").Error!.Value;
        first.Should().Be(new FormulaError(FormulaErrorKind.UncalculatedName, Left(Left(sheet["t"])), new SourceSpan(0, 1), "s"), "the first use is the one calculated first");
        calculation.ResultOf("u").Value.ToDecimal().Should().Be(-2m);
        calculation.Changed.Should().Equal("a", "r", "s", "t", "u");
        Evaluate("r", calculation.ToBindings()).Error!.Value.Kind.Should().Be(FormulaErrorKind.UnboundName, "a formula that failed binds no value");
    }

    [Fact]
    public void ANameTheSheetDefines_IsTheValueOfItsFormula_NeverAnInput()
    {
        FormulaSheet sheet = Sheet(("c", "a + 1"), ("d", "c*2"));
        FormulaBindings inputs = new FormulaBindings().Number("a", 1m).Number("c", 100m);

        FormulaSheetCalculation calculation = FormulaEvaluator.Calculate(sheet, inputs);

        calculation.ResultOf("c").Value.ToDecimal().Should().Be(2m);
        calculation.ResultOf("d").Value.ToDecimal().Should().Be(4m);
        calculation.Changed.Should().Equal("a", "c", "d");
        Evaluate("c", calculation.ToBindings()).Value.ToDecimal().Should().Be(2m);
        Evaluate("c", inputs).Value.ToDecimal().Should().Be(100m, "the inputs given are left as they were");
        calculation.Recalculate(new FormulaBindings().Number("a", 1m).Number("c", 7m)).Changed.Should().BeEmpty();

        FormulaSheet failing = Sheet(("c", "sqrt(a)"), ("d", "c*2"));
        FormulaSheetCalculation failed = FormulaEvaluator.Calculate(failing, new FormulaBindings().Number("a", -1m).Number("c", 100m));
        failed.ResultOf("d").Error!.Value.Kind.Should().Be(FormulaErrorKind.UncalculatedName, "not 200: c is its formula's, which gave none");
        Evaluate("c", failed.ToBindings()).Error!.Value.Kind.Should().Be(FormulaErrorKind.UnboundName);
    }

    [Fact]
    public void TheNamesAskedFor_AreCalculatedWithThoseTheyNeed_InTheOrderOfTheSheet()
    {
        FormulaSheet sheet = Sheet(("x1", "a*2"), ("x2", "sqrt(b)"), ("y", "x1 + 1"), ("z", "x2 + y"), ("é", "y*10"));
        FormulaBindings inputs = new FormulaBindings().Number("a", 1m);

        FormulaSheetCalculation calculation = FormulaEvaluator.Calculate(sheet, inputs, ["y", "x1", "y"]);

        calculation.Names.Should().Equal("x1", "y");
        calculation.ResultOf("y").Value.ToDecimal().Should().Be(3m);
        calculation.TryGetResult("x2", out FormulaResult skipped).Should().BeFalse("an alternative that does not apply is not calculated");
        skipped.Should().Be(default(FormulaResult));
        calculation.Changed.Should().Equal("a", "x1", "y");
        ((Action)(() => calculation.ResultOf("z"))).Should().Throw<ArgumentException>().WithParameterName("name");

        FormulaSheetCalculation accented = FormulaEvaluator.Calculate(sheet, inputs, ["é"]);
        accented.Names.Should().Equal("x1", "y", "é");
        accented.ResultOf("é").Value.ToDecimal().Should().Be(30m, "a name is found after normalization form C");
        accented.TryGetResult("é", out FormulaResult result).Should().BeTrue();
        result.Value.ToDecimal().Should().Be(30m);

        FormulaSheetCalculation again = calculation.Recalculate(new FormulaBindings().Number("a", 5m).Number("b", 4m));
        again.Names.Should().Equal("x1", "y");
        again.ResultOf("y").Value.ToDecimal().Should().Be(11m);
        again.Changed.Should().Equal("a", "x1", "y");
        FormulaEvaluator.Calculate(sheet, inputs, []).Names.Should().BeEmpty();
    }

    [Fact]
    public void ARecalculation_ChangesTheInputsThatChanged_AndTheNamesWhoseValuesTheyChanged()
    {
        FormulaSheet sheet = Sheet(("c", "max(a, 10)"), ("d", "c*2"), ("e", "b + 1"), ("f", "a*0"));
        FormulaSheetCalculation first = FormulaEvaluator.Calculate(sheet, Numbers(("a", 1m), ("b", 1m)));

        first.Changed.Should().Equal("a", "b", "c", "d", "e", "f");

        FormulaSheetCalculation second = first.Recalculate(Numbers(("a", 2m), ("b", 1m)));
        second.Changed.Should().Equal(["a"], "c is still 10, and a*0 still 0");
        FormulaSheetCalculation third = second.Recalculate(Numbers(("a", 20m), ("b", 1m)));
        third.Changed.Should().Equal("a", "c", "d");
        third.ResultOf("d").Value.ToDecimal().Should().Be(40m);
        third.Recalculate(Numbers(("a", 20m), ("b", 5m))).Changed.Should().Equal("b", "e");
        third.Recalculate(Numbers(("a", 20m), ("b", 1m))).Changed.Should().BeEmpty("an input bound again to its value is no change");
        third.Recalculate(Numbers(("a", 20m))).Changed.Should().Equal("b", "e");
        first.Changed.Should().Equal(["a", "b", "c", "d", "e", "f"], "a calculation is immutable");

        FormulaBindings edited = Numbers(("a", 20m), ("b", 1m));
        FormulaSheetCalculation kept = FormulaEvaluator.Calculate(sheet, edited);
        edited.Number("a", 30m);
        kept.Recalculate(edited).Changed.Should().Equal(["a", "c", "d"], "bindings edited in place are compared with the values they had");
    }

    [Fact]
    public void AValue_ChangesWithItsScale_AndWithAnExactForm_ThoughItEqualsTheOneBefore()
    {
        Value.FromDecimal(1.0m).Should().Be(Value.FromDecimal(1.00m), "1.0 and 1.00 are the same number");
        FormulaSheetCalculation scaled = FormulaEvaluator.Calculate(Sheet(("c", "a + 0")), Numbers(("a", 1.0m)));
        scaled.Recalculate(Numbers(("a", 1.00m))).Changed.Should().Equal(["a", "c"], "they print apart");

        Value.Pi.Should().Be(Value.FromDouble(double.Pi), "the same number, one of them with the form π");
        FormulaSheet sine = Sheet(("c", "sin(a)"));
        FormulaSheetCalculation exact = FormulaEvaluator.Calculate(sine, new FormulaBindings().Number("a", Value.Pi));
        exact.ResultOf("c").Value.ToDecimal().Should().Be(0m, "π is an exact angle");
        FormulaSheetCalculation approximate = exact.Recalculate(new FormulaBindings().Number("a", Value.FromDouble(double.Pi)));
        approximate.Changed.Should().Equal("a", "c");
        approximate.ResultOf("c").Value.ToDouble().Should().NotBe(0d, "the sine of a number near π");
        approximate.Recalculate(new FormulaBindings().Number("a", Value.Pi)).Changed.Should().Equal("a", "c");

        FormulaSheet root = Sheet(("r", "sqrt(a)"), ("s", "r*3"));
        FormulaSheetCalculation twice = FormulaEvaluator.Calculate(root, Numbers(("a", 2m)));
        twice.Recalculate(Numbers(("a", 2m))).Changed.Should().BeEmpty("the same form calculated twice is the same");
    }

    [Fact]
    public void AList_ATable_AndAKey_ChangeWithWhatTheyHold()
    {
        FormulaSheet sheet = Sheet(("t", "sum(L)"), ("v", "table(T, k)"));
        FormulaSheetCalculation first = FormulaEvaluator.Calculate(sheet, Inputs([1m, 2m], [("x", 1m), ("y", 2m)], "x"));

        first.Changed.Should().Equal("L", "T", "k", "t", "v");
        first.Recalculate(Inputs([1m, 2.0m], [("x", 1m), ("y", 2m)], "x")).Changed.Should().Equal(["L", "t"], "3 became 3.0");
        first.Recalculate(Inputs([1m, 2m, 0m], [("x", 1m), ("y", 2m)], "x")).Changed.Should().Equal(["L"], "the sum is the same");
        first.Recalculate(Inputs([1m, 2m], [("x", 1m), ("y", 3m)], "x")).Changed.Should().Equal(["T"], "the row read is the same");
        first.Recalculate(Inputs([1m, 2m], [("x", 5m), ("y", 2m)], "x")).Changed.Should().Equal("T", "v");
        first.Recalculate(Inputs([1m, 2m], [("x", 1m), ("y", 2m), ("z", 0m)], "x")).Changed.Should().Equal("T");
        first.Recalculate(Inputs([1m, 2m], [("x", 1m), ("w", 2m)], "x")).Changed.Should().Equal("T");
        first.Recalculate(Inputs([1m, 2m], [("y", 2m), ("x", 1m)], "x")).Changed.Should().BeEmpty("a table is its rows, in any order");
        first.Recalculate(Inputs([1m, 2m], [("x", 1m), ("y", 2m)], "y")).Changed.Should().Equal("k", "v");

        FormulaSheetCalculation none = first.Recalculate(new FormulaBindings());
        none.Changed.Should().Equal("L", "T", "k", "t", "v");
        none.ResultOf("t").Error!.Value.Kind.Should().Be(FormulaErrorKind.UnboundName);
        none.Recalculate(new FormulaBindings()).Changed.Should().BeEmpty("an error the same as the one before is no change");
        none.Recalculate(Inputs([1m, 2m], [("x", 1m), ("y", 2m)], "x")).Changed.Should().Equal("L", "T", "k", "t", "v");
    }

    [Fact]
    public void TheBindingsOfACalculation_PrintAndTraceItsFormulas_WithTheValuesTheyWereCalculatedWith()
    {
        FormulaSheet sheet = Sheet(("am", "M/(Rb*b*h0^2)"), ("xi", "1 - sqrt(1 - 2*am)"), ("t", "sum(L) + table(T, k)"));
        FormulaBindings inputs = Section().List("L", [1m, 2m]).Table("T", [KeyValuePair.Create("x", 0.5m)]).Key("k", "x");
        FormulaSheetCalculation calculation = FormulaEvaluator.Calculate(sheet, inputs);

        FormulaBindings bindings = calculation.ToBindings();

        FormulaPrinter.PrintMath(sheet["xi"], new FormulaValueNotation(bindings, NumberFormat.Fix(3))).Should().Be("1 − √(1 − 2 × 0.363)");
        FormulaEvaluator.Trace(sheet["xi"], bindings).Result.Should().Be(calculation.ResultOf("xi"));
        Evaluate("t", bindings).Value.ToDecimal().Should().Be(3.5m);
        Evaluate("am", bindings).Should().Be(calculation.ResultOf("am"));
        bindings.Number("am", 1m).Number("M", 0m);
        Evaluate("am", calculation.ToBindings()).Should().Be(calculation.ResultOf("am"), "the bindings returned are a copy");
        inputs.Number("M", 0m);
        Evaluate("M", calculation.ToBindings()).Value.ToDecimal().Should().Be(150_000_000m, "and so are the inputs a calculation keeps");
    }

    [Fact]
    public void ACalculation_IsRecalculatedOnManyThreadsAtOnce()
    {
        FormulaSheet sheet = Sheet(("am", "M/(Rb*b*h0^2)"), ("xi", "1 - sqrt(1 - 2*am)"), ("As", "xi*Rb*b*h0/Rs"));
        FormulaSheetCalculation calculation = FormulaEvaluator.Calculate(sheet, Section());
        decimal[] moments = [.. Enumerable.Range(1, 64).Select(index => index * 1_000_000m)];
        FormulaResult[] expected = [.. moments.Select(moment => calculation.Recalculate(Section().Number("M", moment)).ResultOf("As"))];
        FormulaResult[] found = new FormulaResult[moments.Length];

        Parallel.For(0, moments.Length, index => found[index] = calculation.Recalculate(Section().Number("M", moments[index])).ResultOf("As"));

        found.Should().Equal(expected);
        expected.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void AnEmptySheet_CalculatesNothing()
    {
        FormulaSheetCalculation calculation = FormulaEvaluator.Calculate(Sheet(), Numbers(("a", 1m)));

        calculation.Names.Should().BeEmpty();
        calculation.Changed.Should().BeEmpty();
        Evaluate("a", calculation.ToBindings()).Value.ToDecimal().Should().Be(1m);
    }

    [Fact]
    public void NullsEmptyNamesAndNamesNoFormulaDefines_AreRefused()
    {
        FormulaSheet sheet = Sheet(("c", "a + 1"));
        FormulaBindings inputs = Numbers(("a", 1m));
        FormulaSheetCalculation calculation = FormulaEvaluator.Calculate(sheet, inputs);

        ((Action)(() => FormulaEvaluator.Calculate(null!, inputs))).Should().Throw<ArgumentNullException>().WithParameterName("sheet");
        ((Action)(() => FormulaEvaluator.Calculate(sheet, null!))).Should().Throw<ArgumentNullException>().WithParameterName("inputs");
        ((Action)(() => FormulaEvaluator.Calculate(null!, inputs, ["c"]))).Should().Throw<ArgumentNullException>().WithParameterName("sheet");
        ((Action)(() => FormulaEvaluator.Calculate(sheet, null!, ["c"]))).Should().Throw<ArgumentNullException>().WithParameterName("inputs");
        ((Action)(() => FormulaEvaluator.Calculate(sheet, inputs, null!))).Should().Throw<ArgumentNullException>().WithParameterName("names");
        ((Action)(() => FormulaEvaluator.Calculate(sheet, inputs, [null!]))).Should().Throw<ArgumentNullException>().WithParameterName("names");
        ((Action)(() => FormulaEvaluator.Calculate(sheet, inputs, ["a"]))).Should().Throw<ArgumentException>().WithParameterName("names");
        ((Action)(() => FormulaEvaluator.Calculate(sheet, inputs, [string.Empty]))).Should().Throw<ArgumentException>().WithParameterName("names");
        ((Action)(() => calculation.ResultOf(null!))).Should().Throw<ArgumentNullException>().WithParameterName("name");
        ((Action)(() => calculation.ResultOf(string.Empty))).Should().Throw<ArgumentException>().WithParameterName("name");
        ((Action)(() => calculation.ResultOf("a"))).Should().Throw<ArgumentException>().WithParameterName("name");
        ((Action)(() => calculation.TryGetResult(null!, out _))).Should().Throw<ArgumentNullException>().WithParameterName("name");
        ((Action)(() => calculation.TryGetResult(string.Empty, out _))).Should().Throw<ArgumentException>().WithParameterName("name");
        ((Action)(() => calculation.Recalculate(null!))).Should().Throw<ArgumentNullException>().WithParameterName("inputs");
    }

    [Fact]
    public void EverySheet_IsCalculatedAsItsFormulasOneAfterAnother_AndARecalculationAsACalculation()
    {
        decimal[] values = [-1m, 0m, 0.5m, 1m, 1.0m, 2m, 3m];
        Gen<(int[][] Formulas, decimal[] First, decimal[] Second)> sheets = Gen.Int[1, 8].SelectMany(count => Gen.Select(
            Gen.Int[0, 4].Array[count].Array[count],
            Gen.Int[0, values.Length - 1].Select(index => values[index]).Array[2],
            Gen.Int[0, values.Length - 1].Select(index => values[index]).Array[2],
            (formulas, first, second) => (formulas, first, second)));

        sheets.Sample(sample =>
        {
            FormulaSheet sheet = Sheet([.. sample.Formulas.Select((picks, index) => (Name(index), Formula(index, picks)))]);
            FormulaSheetCalculation calculation = FormulaEvaluator.Calculate(sheet, Inputs(sample.First));
            FormulaSheetCalculation recalculation = calculation.Recalculate(Inputs(sample.Second));
            FormulaSheetCalculation fresh = FormulaEvaluator.Calculate(sheet, Inputs(sample.Second));

            Dictionary<string, decimal> before = new(StringComparer.Ordinal) { ["x"] = sample.First[0], ["y"] = sample.First[1] };
            Dictionary<string, decimal> after = new(StringComparer.Ordinal) { ["x"] = sample.Second[0], ["y"] = sample.Second[1] };
            bool inputs = sheet.Inputs.All(input =>
                recalculation.Changed.Contains(input) == (before[input] != after[input] || before[input].Scale != after[input].Scale));
            bool names = sheet.Names.All(name =>
                recalculation.ResultOf(name) == fresh.ResultOf(name)
                && (calculation.ResultOf(name) == recalculation.ResultOf(name) || recalculation.Changed.Contains(name)));
            return Calculated(sheet, Inputs(sample.First), calculation)
                && inputs
                && names
                && recalculation.Changed.SequenceEqual(recalculation.Changed.Distinct())
                && fresh.Changed.SequenceEqual([.. sheet.Inputs, .. sheet.Names])
                && calculation.Recalculate(Inputs(sample.First)).Changed.IsEmpty;
        }, iter: 500, print: sample => string.Join("; ", sample.Formulas.Select((picks, index) => Name(index) + " = " + Formula(index, picks)))
            + " with x, y = " + string.Join(", ", sample.First) + " then " + string.Join(", ", sample.Second));
    }

    // Each formula calculated by hand, in the order of the sheet, with the values of those before it bound to their names:
    // a name defined whose formula failed is not bound, and its use is the error.
    private static bool Calculated(FormulaSheet sheet, FormulaBindings values, FormulaSheetCalculation calculation)
    {
        foreach (string name in sheet.Names)
        {
            FormulaResult result = FormulaEvaluator.Evaluate(sheet[name], values);
            FormulaResult calculated = calculation.ResultOf(name);
            bool same = result.Error is { Kind: FormulaErrorKind.UnboundName } error
                ? calculated.Error == error with { Kind = FormulaErrorKind.UncalculatedName }
                : calculated == result;
            if (!same)
            {
                return false;
            }

            if (result.Succeeded)
            {
                values.Number(name, result.Value);
            }
        }

        return calculation.Names.SequenceEqual(sheet.Names);
    }

    private static string Name(int index) => "f" + index.ToString(CultureInfo.InvariantCulture);

    // The formula of f<index>: an operand of x and y, then each earlier name it uses with an operator; an operator may fail,
    // a square root out of its domain or a division by zero, and so may the formulas after it.
    private static string Formula(int index, int[] picks)
    {
        string formula = picks[index] switch
        {
            0 => "x",
            1 => "y",
            2 => "sqrt(x)",
            3 => "x/y",
            _ => "1",
        };

        for (int earlier = 0; earlier < index; earlier++)
        {
            formula = picks[earlier] switch
            {
                0 => formula,
                1 => formula + " + " + Name(earlier),
                2 => "(" + formula + ") * " + Name(earlier),
                3 => "(" + formula + ") / " + Name(earlier),
                _ => formula + " - " + Name(earlier),
            };
        }

        return formula;
    }

    private static FormulaBindings Section() => Numbers(("M", 150_000_000m), ("Rb", 14.5m), ("b", 220m), ("h0", 360m), ("Rs", 350m));

    private static FormulaBindings Numbers(params (string Name, decimal Value)[] numbers)
    {
        FormulaBindings bindings = new();
        foreach ((string name, decimal value) in numbers)
        {
            bindings.Number(name, value);
        }

        return bindings;
    }

    private static FormulaBindings Inputs(decimal[] xy) => Numbers(("x", xy[0]), ("y", xy[1]));

    private static FormulaBindings Inputs(decimal[] list, (string Key, decimal Value)[] rows, string key) => new FormulaBindings()
        .List("L", list)
        .Table("T", rows.Select(row => KeyValuePair.Create(row.Key, row.Value)))
        .Key("k", key);

    private static FormulaNode Left(FormulaNode node) => ((FormulaBinary)node).Left;

    private static FormulaResult Evaluate(string text, FormulaBindings bindings) => FormulaEvaluator.Evaluate(Read(text), bindings);

    private static FormulaNode Read(string text)
    {
        FormulaParseResult parsed = FormulaParser.Parse(text);
        parsed.Succeeded.Should().BeTrue(text + " reads");
        return parsed.Root!;
    }

    private static FormulaSheet Sheet(params (string Name, string Text)[] formulas)
    {
        FormulaSheetResult result = FormulaSheet.Create(formulas.Select(formula => KeyValuePair.Create(formula.Name, Read(formula.Text))));
        result.Error.Should().BeNull();
        return result.Sheet!;
    }
}
