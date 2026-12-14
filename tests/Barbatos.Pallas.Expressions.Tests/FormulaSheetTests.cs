// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Immutable;
using System.Globalization;
using Barbatos.Pallas.Expressions.Tests.Support;
using CsCheck;

namespace Barbatos.Pallas.Expressions.Tests;

/// <summary>
/// Sheets of formulas (docs/FORMULAS.md §7): the order they are calculated in, their inputs, what each uses and is used
/// by, and the three reasons formulas make no sheet, each with the formula and the part at fault.
/// </summary>
public sealed class FormulaSheetTests
{
    [Fact]
    public void ASheetWrittenInOrder_IsCalculatedInThatOrder_AndItsInputsAreTheNamesNoFormulaDefines()
    {
        FormulaSheet sheet = Sheet(("am", "M/(Rb*b*h0^2)"), ("xi", "1 - sqrt(1 - 2*am)"), ("As", "xi*Rb*b*h0/Rs"));

        sheet.Names.Should().Equal("am", "xi", "As");
        sheet.Inputs.Should().Equal("M", "Rb", "b", "h0", "Rs");
        sheet.Lists.Should().BeEmpty();
        sheet.Tables.Should().BeEmpty();
        sheet.Keys.Should().BeEmpty();
        FormulaPrinter.Print(sheet["xi"]).Should().Be("1-sqrt(1-2*am)");
    }

    [Fact]
    public void AFormulaNeededEarlier_IsMovedToJustBeforeTheFirstThatNeedsIt()
    {
        Sheet(("As", "xi*Rs"), ("total", "1"), ("xi", "2*am"), ("am", "M")).Names.Should().Equal("am", "xi", "As", "total");
        Sheet(("c", "a + b"), ("a", "1"), ("b", "a*2")).Names.Should().Equal("a", "b", "c");
        Sheet(("c", "b + a"), ("a", "1"), ("b", "a*2")).Names.Should().Equal(["a", "b", "c"], "the names a formula uses are reached in the order it uses them");
        Sheet(("c", "b + a"), ("b", "2"), ("a", "1")).Names.Should().Equal("b", "a", "c");
    }

    [Fact]
    public void WhatAFormulaUses_AndWhatUsesAName_AreInTheOrderOfTheText_AndOfTheSheet()
    {
        FormulaSheet sheet = Sheet(("am", "M/(Rb*b*h0^2)"), ("xi", "1 - sqrt(1 - 2*am)"), ("As", "xi*Rb*b*h0/Rs + 0*xi"));

        sheet.Uses("As").Should().Equal("xi", "Rb", "b", "h0", "Rs");
        sheet.Uses("xi").Should().Equal("am");
        sheet.Uses("M").Should().BeEmpty("an input has no formula");
        sheet.Uses("nothing").Should().BeEmpty();
        sheet.UsedBy("Rb").Should().Equal("am", "As");
        sheet.UsedBy("am").Should().Equal("xi");
        sheet.UsedBy("xi").Should().Equal("As");
        sheet.UsedBy("As").Should().BeEmpty();
        sheet.UsedBy("nothing").Should().BeEmpty();
        Sheet(("n", "-a - (-b)")).Uses("n").Should().Equal(["a", "b"], "a name under a sign or in parentheses is used");
    }

    [Fact]
    public void ListsTablesAndKeys_AreInputs_AndANameMayBeOneInSeveralRoles()
    {
        FormulaSheet sheet = Sheet(("q", "sum(L) + table(Cover, exposure)*n"), ("r", "q + sum(n) + table(Cover, k2)"));

        sheet.Inputs.Should().Equal("n");
        sheet.Lists.Should().Equal("L", "n");
        sheet.Tables.Should().Equal("Cover");
        sheet.Keys.Should().Equal("exposure", "k2");
        sheet.Uses("r").Should().Equal("q", "n", "Cover", "k2");
        sheet.UsedBy("Cover").Should().Equal("q", "r");
    }

    [Fact]
    public void AName_IsFoundAfterUnicodeNormalization_AsAFormulaReadsIt()
    {
        string composed = "é";
        string decomposed = "é";
        FormulaSheet sheet = Sheet((decomposed, "1"), ("x", composed + " + 1"), ("o\u0304", decomposed + "*2"));

        sheet.Names.Should().Equal(composed, "x", "\u014D");
        sheet.TryGetFormula(decomposed, out FormulaNode? formula).Should().BeTrue();
        FormulaPrinter.Print(formula!).Should().Be("1");
        sheet[composed].Should().BeSameAs(formula);
        sheet.Uses("x").Should().Equal(composed);
        sheet.Uses("o\u0304").Should().Equal(composed);
        sheet.UsedBy(decomposed).Should().Equal("x", "\u014D");
        sheet.Inputs.Should().BeEmpty("the name the formula uses is the name defined");
    }

    [Fact]
    public void ANameNoFormulaDefines_HasNoFormula()
    {
        FormulaSheet sheet = Sheet(("a", "b + 1"));

        sheet.TryGetFormula("b", out FormulaNode? formula).Should().BeFalse();
        formula.Should().BeNull();
        ((Func<FormulaNode>)(() => sheet["b"])).Should().Throw<KeyNotFoundException>().WithMessage("*\"b\"*");
    }

    [Fact]
    public void ANameDefinedTwice_IsTheFirstError_AtItsSecondFormula()
    {
        FormulaNode second = Read("a*2");
        FormulaSheetResult result = FormulaSheet.Create([new("a", Read("b")), new("b", Read("1")), new("a", second), new("b", Read("3"))]);

        result.Succeeded.Should().BeFalse();
        result.Sheet.Should().BeNull();
        result.Error!.Kind.Should().Be(FormulaSheetErrorKind.DuplicateName);
        result.Error.Name.Should().Be("a");
        result.Error.Node.Should().BeSameAs(second);
        result.Error.Span.Should().Be(second.Span);
        result.Error.Cycle.Should().BeEmpty();
        Error(("é", "1"), ("é", "2")).Kind.Should().Be(FormulaSheetErrorKind.DuplicateName, "the two are one name after normalization");
    }

    [Theory]
    [InlineData("sum(a)", 4, FormulaNameRole.List)]
    [InlineData("table(a, k)", 6, FormulaNameRole.Table)]
    [InlineData("1 + table(T, a)", 13, FormulaNameRole.Key)]
    public void ADefinedNameUsedAsAListATableOrAKey_IsNotANumber(string text, int start, FormulaNameRole role)
    {
        FormulaSheetError error = Error(("a", "1"), ("s", text));

        error.Kind.Should().Be(FormulaSheetErrorKind.NotANumber);
        error.Name.Should().Be("s");
        error.Node.Should().BeOfType<FormulaName>().Which.Role.Should().Be(role);
        error.Span.Should().Be(new SourceSpan(start, 1));
        error.Cycle.Should().BeEmpty();
    }

    [Fact]
    public void AFormulaThatNeedsItsOwnValue_IsACycle_ClosedByTheUseThatReachesBack()
    {
        FormulaSheetError itself = Error(("a", "a + 1"));
        itself.Kind.Should().Be(FormulaSheetErrorKind.Cycle);
        itself.Cycle.Should().Equal("a");
        itself.Name.Should().Be("a");
        itself.Span.Should().Be(new SourceSpan(0, 1));

        FormulaSheetError two = Error(("a", "b + 1"), ("b", "2*a"));
        two.Cycle.Should().Equal("a", "b");
        two.Name.Should().Be("b");
        two.Node.Should().BeOfType<FormulaName>().Which.Name.Should().Be("a");
        two.Span.Should().Be(new SourceSpan(2, 1));

        FormulaSheetError three = Error(("x", "a"), ("a", "b"), ("b", "c"), ("c", "d + a*a"), ("d", "1"));
        three.Cycle.Should().Equal(["a", "b", "c"], "x leads to the cycle and is not in it");
        three.Name.Should().Be("c");
        three.Span.Should().Be(new SourceSpan(4, 1), "the first use of a in c");
    }

    [Fact]
    public void TheErrorsAreFound_DuplicatesFirst_ThenMisusedNames_ThenCycles()
    {
        Error(("a", "a"), ("b", "1"), ("b", "2")).Kind.Should().Be(FormulaSheetErrorKind.DuplicateName);
        Error(("a", "a"), ("s", "sum(a)")).Kind.Should().Be(FormulaSheetErrorKind.NotANumber);
        Error(("s", "sum(a)"), ("t", "sum(b)"), ("a", "1"), ("b", "1")).Name.Should().Be("s", "the first formula given with a misused name");
    }

    [Fact]
    public void AChainOfAnyLength_IsOrdered_WithoutTheStackOfCalls()
    {
        const int Length = 20_000;
        List<(string, string)> formulas = [.. Enumerable.Range(1, Length).Reverse().Select(index => (Name(index), Name(index - 1) + " + 1"))];

        FormulaSheet sheet = Sheet([.. formulas]);

        sheet.Names.Should().Equal(Enumerable.Range(1, Length).Select(Name));
        sheet.Inputs.Should().Equal(Name(0));
        Error([.. formulas, (Name(0), Name(Length))]).Cycle.Should().HaveCount(Length + 1);
    }

    [Fact]
    public void EverySheetOfFormulasThatUseEarlierOnes_IsOrdered_SoThatEachFollowsWhatItUses()
    {
        Gen<(bool[][] Uses, int[] Keys)> sheets = Gen.Int[1, 12].SelectMany(count => Gen.Select(
            Gen.Bool.Array[count].Array[count],
            Gen.Int[0, 1000].Array[count],
            (uses, keys) => (uses, keys)));

        sheets.Sample(sample =>
        {
            int count = sample.Keys.Length;
            (string, string)[] written = [.. Enumerable.Range(0, count).Select(index => (Name(index), Formula(index, sample.Uses[index])))];
            (string, string)[] given = [.. Enumerable.Range(0, count).OrderBy(index => sample.Keys[index]).ThenBy(index => index).Select(index => written[index])];

            FormulaSheet sheet = Sheet(given);
            List<string> order = [.. sheet.Names];
            bool follows = order.All(name => sheet.Uses(name).All(use => !sheet.TryGetFormula(use, out _) || order.IndexOf(use) < order.IndexOf(name)));
            return follows
                && order.Order(StringComparer.Ordinal).SequenceEqual(written.Select(formula => formula.Item1).Order(StringComparer.Ordinal))
                && Sheet(written).Names.SequenceEqual(written.Select(formula => formula.Item1))
                && sheet.Inputs.SequenceEqual(["x"]);
        }, iter: 500);
    }

    [Fact]
    public void EveryCycle_ListsNamesThatEachUseTheNext_TheLastUsingTheFirst()
    {
        Gen<(bool[][] Uses, int Back)> sheets = Gen.Int[2, 10].SelectMany(count => Gen.Select(
            Gen.Bool.Array[count].Array[count],
            Gen.Int[0, count - 1],
            (uses, back) => (uses, back)));

        sheets.Sample(sample =>
        {
            int count = sample.Uses.Length;
            List<(string, string)> formulas = [.. Enumerable.Range(0, count).Select(index => (Name(index), Formula(index, sample.Uses[index])))];
            formulas[sample.Back] = (Name(sample.Back), Formula(sample.Back, sample.Uses[sample.Back]) + " + " + Name(count - 1));
            formulas[count - 1] = (Name(count - 1), Formula(count - 1, sample.Uses[count - 1]) + " + " + Name(sample.Back));
            Dictionary<string, FormulaNode> read = formulas.ToDictionary(formula => formula.Item1, formula => Read(formula.Item2));

            FormulaSheetError error = Error([.. formulas]);
            ImmutableArray<string> cycle = error.Cycle;
            bool uses = Enumerable.Range(0, cycle.Length).All(index => Names(read[cycle[index]]).Contains(cycle[(index + 1) % cycle.Length]));
            return error.Kind == FormulaSheetErrorKind.Cycle
                && error.Name == cycle[^1]
                && error.Node is FormulaName { Name: string closing } && closing == cycle[0]
                && read[error.Name].Span.Contains(error.Span)
                && uses;
        }, iter: 500);
    }

    [Fact]
    public void NullsAndEmptyNames_AreRefused()
    {
        FormulaSheet sheet = Sheet(("a", "1"));

        ((Action)(() => FormulaSheet.Create(null!))).Should().Throw<ArgumentNullException>().WithParameterName("formulas");
        ((Action)(() => FormulaSheet.Create([new("a", null!)]))).Should().Throw<ArgumentNullException>().WithParameterName("formulas");
        ((Action)(() => FormulaSheet.Create([new(string.Empty, Read("1"))]))).Should().Throw<ArgumentException>().WithParameterName("formulas");
        ((Action)(() => FormulaSheet.Create([new(null!, Read("1"))]))).Should().Throw<ArgumentException>().WithParameterName("formulas");
        ((Action)(() => sheet.TryGetFormula(null!, out _))).Should().Throw<ArgumentNullException>().WithParameterName("name");
        ((Action)(() => _ = sheet[null!])).Should().Throw<ArgumentNullException>().WithParameterName("name");
        ((Action)(() => sheet.Uses(null!))).Should().Throw<ArgumentNullException>().WithParameterName("name");
        ((Action)(() => sheet.UsedBy(null!))).Should().Throw<ArgumentNullException>().WithParameterName("name");
    }

    private static string Name(int index) => "f" + index.ToString(CultureInfo.InvariantCulture);

    // The formula of f<index>: x, plus each earlier name it uses.
    private static string Formula(int index, bool[] uses) =>
        string.Join(" + ", Enumerable.Range(0, index).Where(earlier => uses[earlier]).Select(Name).Prepend("x"));

    private static FormulaNode Read(string text)
    {
        FormulaParseResult parsed = FormulaParser.Parse(text);
        parsed.Succeeded.Should().BeTrue(text + " reads");
        return parsed.Root!;
    }

    private static IEnumerable<string> Names(FormulaNode formula) => FormulaTree.Nodes(formula).OfType<FormulaName>().Select(name => name.Name);

    private static FormulaSheetResult Create(params (string Name, string Text)[] formulas) =>
        FormulaSheet.Create(formulas.Select(formula => KeyValuePair.Create(formula.Name, Read(formula.Text))));

    private static FormulaSheet Sheet(params (string Name, string Text)[] formulas)
    {
        FormulaSheetResult result = Create(formulas);
        result.Error.Should().BeNull();
        result.Succeeded.Should().BeTrue();
        return result.Sheet!;
    }

    private static FormulaSheetError Error(params (string Name, string Text)[] formulas)
    {
        FormulaSheetResult result = Create(formulas);
        result.Succeeded.Should().BeFalse();
        result.Sheet.Should().BeNull();
        return result.Error!;
    }
}
