// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Globalization;
using Barbatos.Pallas.Expressions;
using Barbatos.Pallas.Expressions.Tests.Support;
using CsCheck;

namespace Barbatos.Pallas.Engine.Tests;

/// <summary>
/// A formula calculated step by step (docs/FORMULAS.md §6): every operation with its value and its stage, and the formula
/// printed reduced stage by stage, as a calculation sheet shows it.
/// </summary>
public sealed class FormulaTraceTests
{
    // The formula with its values, then each stage to the result, in Norm1.
    public static TheoryData<string, string> Stages => new()
    {
        { "1 - sqrt(1 - 2*am)", "1 − √(1 − 2 × 0.183) = 1 − √(1 − 0.366) = 1 − √(0.634) = 1 − 0.7962411695 = 0.2037588305" },
        { "M / (b * h0^2)", "60 / (0.22 × 0.36²) = 60 / (0.22 × 0.1296) = 60 / 0.028512 = 2104.377104" },
        { "max(H/500, c/20, 15)", "max(3000 / 500, 25 / 20, 15) = max(6, 1.25, 15) = 15" },
        {
            "Rb*bw*x*(h - 0.5*x) + Rsc*As*(h - a)",
            "11.5 × 220 × 75 × (360 − 0.5 × 75) + 280 × 226 × (360 − 40) = 2530 × 75 × (360 − 37.5) + 63280 × 320"
                + " = 189750 × 322.5 + 20249600 = 61194375 + 20249600 = 81443975"
        },
        { "(a + b) * c", "(40 + 0.22) × 25 = 40.22 × 25 = 1005.5" },
        { "((a + b)) * 2", "((40 + 0.22)) × 2 = 40.22 × 2 = 80.44" },
        { "x * -(a + b)", "75 × −(40 + 0.22) = 75 × (−40.22) = −3016.5" },
        { "-(-(a + b))", "−(−(40 + 0.22)) = 40.22" },
        { "-M / b", "−60 / 0.22 = −272.7272727" },
        { "2 * -5", "2 × −5 = −10" },
        { "n^2 * 3", "(−5)² × 3 = 25 × 3 = 75" },
        { "x^(1/2) + 1", "75^(1 / 2) + 1 = 75^0.5 + 1 = 8.660254038 + 1 = 9.660254038" },
        { "abs(n - 3)", "|(−5) − 3| = |−8| = 8" },
        { "table(T, k) * 2", "1.5 × 2 = 3" },
        { "sum(L) / 3", "(0.1 + 0.2 + 0.3) / 3 = 0.6 / 3 = 0.2" },
        { "-M", "−60" },
        { "M", "60" },
    };

    // Each step as its canonical text, its stage and its value, in the order calculated.
    public static TheoryData<string, string> Steps => new()
    {
        { "1 - sqrt(1 - 2*am)", "2*am@1=0.366; 1-2*am@2=0.634; sqrt(1-2*am)@3=0.796241169495775; 1-sqrt(1-2*am)@4=0.203758830504225" },
        { "max(H/500, c/20, 15)", "H/500@1=6; c/20@1=1.25; max(H/500,c/20,15)@2=15" },
        { "Rb*bw + (h - a)", "Rb*bw@1=2530.0; h-a@1=320; Rb*bw+(h-a)@2=2850.0" },
        { "-(-(a + b))", "a+b@1=40.22; -(a+b)@1=-40.22; -(-(a+b))@1=40.22" },
        { "x * -5 + -M", "x*-5@1=-375; x*-5+-M@2=-435" },
        { "sum(L) / 3", "sum(L)@1=0.6; sum(L)/3@2=0.2" },
        { "table(T, k) * 2", "table(T,k)*2@1=3.0" },
        { "0^0 + 1", "0^0@1=1; 0^0+1@2=2" },
        { "M", "" },
        { "(M)", "" },
        { "-M", "" },
        { "-table(T, k)", "" },
    };

    [Theory]
    [MemberData(nameof(Stages))]
    public void AFormula_IsPrintedStageByStage_FromItsValuesToItsResult(string text, string expected)
    {
        FormulaNode formula = FormulaParser.Parse(text).Root!;
        FormulaBindings bindings = Bindings();
        FormulaTrace trace = FormulaEvaluator.Trace(formula, bindings);
        FormulaValueNotation values = new(bindings, NumberFormat.Norm1);

        IEnumerable<string> lines = Enumerable.Range(0, trace.Stages + 1).Select(stage =>
            FormulaPrinter.PrintMath(formula, new FormulaStepNotation(trace.Steps.Where(step => step.Stage <= stage), NumberFormat.Norm1, values)));

        string.Join(" = ", lines).Should().Be(expected);
        trace.Result.Should().Be(FormulaEvaluator.Evaluate(formula, bindings));
    }

    [Theory]
    [MemberData(nameof(Steps))]
    public void EveryOperation_IsAStep_WithItsStageAndItsValue_InTheOrderCalculated(string text, string expected)
    {
        FormulaTrace trace = FormulaEvaluator.Trace(FormulaParser.Parse(text).Root!, Bindings());

        string.Join("; ", trace.Steps.Select(Describe)).Should().Be(expected);
        trace.Stages.Should().Be(trace.Steps.IsEmpty ? 0 : trace.Steps[^1].Stage);
        trace.Result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void AFailedCalculation_KeepsTheStepsBeforeItsError()
    {
        FormulaTrace trace = FormulaEvaluator.Trace(FormulaParser.Parse("a*b + sqrt(a - x) * 2").Root!, Bindings());

        (trace.Result.Error!.Value.Kind, trace.Result.Error.Value.Span).Should().Be((FormulaErrorKind.OutOfDomain, new SourceSpan(6, 11)));
        trace.Result.Error.Value.Node.ToString().Should().Be("sqrt(a-x)");
        string.Join("; ", trace.Steps.Select(Describe)).Should().Be("a*b@1=8.80; a-x@1=-35");
        trace.Stages.Should().Be(1);
    }

    [Fact]
    public void AFailedCalculation_OnANameOrARow_HasNoStep()
    {
        FormulaTrace unbound = FormulaEvaluator.Trace(FormulaParser.Parse("q + a*b").Root!, Bindings());
        FormulaTrace missing = FormulaEvaluator.Trace(FormulaParser.Parse("table(T, j) * 2").Root!, Bindings().Key("j", "B"));

        unbound.Result.Error!.Value.Kind.Should().Be(FormulaErrorKind.UnboundName);
        unbound.Steps.Should().BeEmpty();
        unbound.Stages.Should().Be(0);
        missing.Result.Error!.Value.Kind.Should().Be(FormulaErrorKind.MissingRow);
        missing.Steps.Should().BeEmpty();
    }

    [Fact]
    public void AStep_IsWrittenByTheFormat_WhichIsGivenTheStep()
    {
        FormulaNode formula = FormulaParser.Parse("max(H/500, c/20) * 2").Root!;
        FormulaTrace trace = FormulaEvaluator.Trace(formula, Bindings());
        FormulaStepNotation stage = new(trace.Steps.Where(step => step.Stage == 1), step => "[" + FormulaPrinter.Print(step.Node) + "@" + step.Stage + "]");

        FormulaPrinter.PrintMath(formula, stage).Should().Be("max([H/500@1], [c/20@1]) × 2");
    }

    [Fact]
    public void AStep_IsRoundedOnlyInItsText()
    {
        FormulaNode formula = FormulaParser.Parse("1 - sqrt(1 - 2*am)").Root!;
        FormulaBindings bindings = Bindings();
        FormulaTrace trace = FormulaEvaluator.Trace(formula, bindings);
        FormulaStepNotation stage = new(trace.Steps.Where(step => step.Stage <= 3), NumberFormat.Fix(3), new FormulaValueNotation(bindings, NumberFormat.Fix(3)));

        FormulaPrinter.PrintMath(formula, stage).Should().Be("1 − 0.796", "a written number keeps its text");
        trace.Steps[2].Value.ToDecimal().Should().Be(0.796241169495775m);
        trace.Result.Value.ToDecimal().Should().Be(0.203758830504225m, "1 minus the root as held, not as written");
    }

    [Fact]
    public void AStepNotation_ReadsNamesNumbersAndValues_AsTheNotationItIsGivenSays()
    {
        FormulaNode formula = FormulaParser.Parse("max(M, table(T, k)) + sum(L) * (a - 0.5) + q").Root!;
        FormulaBindings bindings = Bindings();
        FormulaTrace trace = FormulaEvaluator.Trace(FormulaParser.Parse("a - 0.5").Root!, bindings);
        FormulaValueNotation values = new(bindings, (_, value) => value.ToDecimal().ToString(CultureInfo.InvariantCulture).Replace('.', ','), new Comma());
        FormulaStepNotation notation = new([], NumberFormat.Norm1, values);

        FormulaPrinter.PrintMath(formula, notation).Should().Be("max(60; 1,5) + (0,1 + 0,2 + 0,3) × (40 − 0,5) + q̃");
        notation.ArgumentSeparator.Should().Be("; ");
        notation.Symbol(Name("q")).Should().Be("q̃");
        notation.DrawnSymbol(Name("h0")).Should().Equal(new FormulaSymbolPart("h", IsSubscript: false), new FormulaSymbolPart("0", IsSubscript: true));
        notation.DrawnSymbol(Name("q")).Should().BeNull();
        notation.Table(Name("U"), Name("k")).Should().Be("U{k}");
        notation.Number((FormulaNumber)FormulaParser.Parse("0.5").Root!).Should().Be("0,5");
        notation.ValueOf(Name("M"))!.Text.Should().Be("60");
        notation.ValuesOf(Name("L"))!.Select(value => value.Text).Should().Equal("0,1", "0,2", "0,3");
        notation.RowOf(Name("T"), Name("k"))!.Text.Should().Be("1,5");
        notation.ResultOf(trace.Steps[0].Node).Should().BeNull("a step not given is written as it is");
    }

    [Fact]
    public void AStepNotation_AsksTheNotationItIsGiven_ForThePartsItHasNoStepFor()
    {
        FormulaNode formula = FormulaParser.Parse("(a + b) * (h - x)").Root!;
        FormulaBindings bindings = Bindings();
        FormulaTrace trace = FormulaEvaluator.Trace(formula, bindings);
        FormulaStepNotation first = new([trace.Steps[0]], NumberFormat.Norm1, new FormulaValueNotation(bindings, NumberFormat.Norm1));
        FormulaStepNotation both = new([trace.Steps[1]], step => "<" + step.Value.ToDecimal().ToString(CultureInfo.InvariantCulture) + ">", first);

        FormulaPrinter.PrintMath(formula, first).Should().Be("40.22 × (360 − 75)");
        FormulaPrinter.PrintMath(formula, both).Should().Be("40.22 × <285>");
    }

    [Fact]
    public void AStepNotation_LaysTheValuesOut_AsAFormulaIsDrawn()
    {
        FormulaNode formula = FormulaParser.Parse("M / (b * h0^2)").Root!;
        FormulaBindings bindings = Bindings();
        FormulaTrace trace = FormulaEvaluator.Trace(formula, bindings);

        FormulaLayout layout = FormulaPrinter.Layout(formula, new FormulaStepNotation(trace.Steps.Where(step => step.Stage <= 2), NumberFormat.Norm1, new FormulaValueNotation(bindings, NumberFormat.Norm1)));

        FormulaFraction fraction = layout.Should().BeOfType<FormulaFraction>().Subject;
        FormulaAtom numerator = fraction.Numerator.Should().BeOfType<FormulaAtom>().Subject;
        FormulaAtom denominator = fraction.Denominator.Should().BeOfType<FormulaAtom>().Subject;
        (numerator.Text, numerator.Kind).Should().Be(("60", FormulaAtomKind.Value));
        (denominator.Text, denominator.Kind).Should().Be(("0.028512", FormulaAtomKind.Value));
    }

    [Fact]
    public void TraceAndAStepNotation_RefuseNull()
    {
        FormulaNode formula = FormulaParser.Parse("a + b").Root!;
        FormulaStep[] steps = [.. FormulaEvaluator.Trace(formula, Bindings()).Steps];
        FormulaStepNotation notation = new(steps, NumberFormat.Norm1);

        ((Action)(() => FormulaEvaluator.Trace(null!, new FormulaBindings()))).Should().Throw<ArgumentNullException>().WithParameterName("formula");
        ((Action)(() => FormulaEvaluator.Trace(formula, null!))).Should().Throw<ArgumentNullException>().WithParameterName("bindings");
        ((Action)(() => _ = new FormulaStepNotation(null!, NumberFormat.Norm1))).Should().Throw<ArgumentNullException>().WithParameterName("steps");
        ((Action)(() => _ = new FormulaStepNotation([null!], NumberFormat.Norm1))).Should().Throw<ArgumentNullException>().WithParameterName("steps");
        ((Action)(() => _ = new FormulaStepNotation(steps, (Func<FormulaStep, string>)null!))).Should().Throw<ArgumentNullException>().WithParameterName("format");
        ((Action)(() => notation.ResultOf(null!))).Should().Throw<ArgumentNullException>().WithParameterName("part");
        notation.ResultOf(formula)!.Text.Should().Be("40.22");
    }

    [Fact]
    public void EveryFormula_IsCalculatedAsEvaluateDoes_OneStepPerOperation_EachAfterItsOperands()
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

            FormulaNode formula = FormulaParser.Parse(text).Root!;
            FormulaTrace trace = FormulaEvaluator.Trace(formula, bindings);
            List<FormulaNode> operations = [];
            Dictionary<FormulaNode, int> stages = [];
            Operations(formula, operations, stages);
            bool inOrder = trace.Steps.Length <= operations.Count
                && trace.Steps.Select(step => step.Node).SequenceEqual(operations.Take(trace.Steps.Length))
                && trace.Steps.All(step => step.Stage == stages[step.Node]);

            bool reduced = true;
            if (trace.Result.Succeeded && trace.Stages > 0)
            {
                FormulaStep last = trace.Steps[^1];
                reduced = trace.Steps.Length == operations.Count
                    && last.Node == Unwrapped(formula)
                    && last.Value == trace.Result.Value
                    && FormulaPrinter.PrintMath(formula, new FormulaStepNotation(trace.Steps, step => "<" + step.Stage + ">")) == "<" + trace.Stages + ">";
            }

            return trace.Result == FormulaEvaluator.Evaluate(formula, bindings)
                && trace.Stages == (trace.Steps.IsEmpty ? 0 : trace.Steps.Max(step => step.Stage))
                && inOrder
                && reduced;
        }, iter: 500, print: sample => $"\"{sample.Item1}\"");
    }

    private static FormulaBindings Bindings() => new FormulaBindings()
        .Number("am", 0.183m).Number("M", 60m).Number("b", 0.22m).Number("h0", 0.36m).Number("H", 3000m).Number("c", 25m)
        .Number("Rb", 11.5m).Number("bw", 220m).Number("x", 75m).Number("h", 360m).Number("Rsc", 280m).Number("As", 226m)
        .Number("a", 40m).Number("n", -5m)
        .List("L", [0.1m, 0.2m, 0.3m])
        .Table("T", [KeyValuePair.Create("A", 1.5m)]).Key("k", "A");

    private static string Describe(FormulaStep step) =>
        FormulaPrinter.Print(step.Node) + "@" + step.Stage + "=" + step.Value.ToDecimal().ToString(CultureInfo.InvariantCulture);

    private static FormulaNode Unwrapped(FormulaNode node) => node is FormulaGroup group ? Unwrapped(group.Inner) : node;

    // The operations of a formula in the order a calculation does them, each with its stage, worked out from the tree
    // alone: the operands from left to right, then the operation; a sign at the stage of what it signs, and no step
    // when that is a value.
    private static int Operations(FormulaNode node, List<FormulaNode> operations, Dictionary<FormulaNode, int> stages)
    {
        int stage = node switch
        {
            FormulaGroup group => Operations(group.Inner, operations, stages),
            FormulaNegation negation => Operations(negation.Operand, operations, stages),
            FormulaBinary binary => 1 + Math.Max(Operations(binary.Left, operations, stages), Operations(binary.Right, operations, stages)),
            FormulaCall { Function.Name: "table" } => 0,
            FormulaCall call => 1 + call.Arguments.Select(argument => Operations(argument, operations, stages)).DefaultIfEmpty(0).Max(),
            _ => 0,
        };

        if (stage > 0 && node is not FormulaGroup)
        {
            operations.Add(node);
            stages[node] = stage;
        }

        return stage;
    }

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
