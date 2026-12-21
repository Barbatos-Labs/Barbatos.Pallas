// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

namespace Barbatos.Pallas.Expressions.Tests;

/// <summary>
/// The examples of the package README, run as written: a README that drifts from the API is a defect.
/// </summary>
public sealed class ReadmeTests
{
    [Fact]
    public void ParsingAnExpression()
    {
        ParseResult result = ExpressionParser.Parse("6÷2(1+2)", SyntaxContext.Calculate);

        result.Succeeded.Should().BeTrue();
        SyntaxNode tree = result.Root!;
        tree.ToString().Should().Be("6÷2(1+2)", "an omitted × binds tighter than ÷ (manual p. 29)");
        tree.Should().BeOfType<BinaryExpression>().Which.Operator.Should().Be(BinaryOperator.Divide);
    }

    [Fact]
    public void AnErrorCarriesItsCodeAndSpan()
    {
        ParseResult result = ExpressionParser.Parse("2+", SyntaxContext.Calculate);

        result.Succeeded.Should().BeFalse();
        SyntaxDiagnostic error = result.Diagnostic!.Value;
        error.Code.Should().Be(SyntaxErrorCode.MissingOperand);
        error.Span.Should().Be(new SourceSpan(2, 0));
        error.Span.End.Should().Be(2);
    }

    [Fact]
    public void EachApplicationReadsItsOwnSyntax()
    {
        ExpressionParser.Parse("1F+b101", new SyntaxContext(CalculatorApp.BaseN)).Succeeded.Should().BeTrue();
        ExpressionParser.Parse("Sum(A1:B3)", new SyntaxContext(CalculatorApp.Spreadsheet)).Succeeded.Should().BeTrue();
        ExpressionParser.Parse("2∠45", new SyntaxContext(CalculatorApp.Complex)).Succeeded.Should().BeTrue();

        // Relations are read only when Verify is on (manual p. 73).
        ExpressionParser.Parse("1≤1<1+1", SyntaxContext.Calculate).Succeeded.Should().BeFalse();
        ExpressionParser.Parse("1≤1<1+1", new SyntaxContext(CalculatorApp.Calculate, AllowRelations: true)).Succeeded.Should().BeTrue();
    }

    [Fact]
    public void PrintingATreeBack()
    {
        SyntaxNode tree = ExpressionParser.Parse("sqrt(2)*pi", SyntaxContext.Calculate).Root!;

        LinearPrinter.Print(tree, SyntaxContext.Calculate).Should().Be("√(2)×π");
        LatexPrinter.Print(tree).Should().Be(@"\sqrt{2}\times \pi ");
        SyntaxEquivalence.AreEquivalent(tree, ExpressionParser.Parse("√(2)×π", SyntaxContext.Calculate).Root!).Should().BeTrue();
    }

    [Fact]
    public void PrintingOneName()
    {
        SyntaxSymbol avogadro = SyntaxVocabulary.Standard.Symbols.First(symbol => symbol.Text == "@N_A");

        LatexPrinter.Print(avogadro).Should().Be("N_{A}");
    }

    [Fact]
    public void ReadingAndPrintingAFormula()
    {
        FormulaParseResult formula = FormulaParser.Parse("M / (b × h₀^2)");

        formula.Numbers.Should().Equal("M", "b", "h₀");
        FormulaPrinter.Print(formula.Root!).Should().Be("M/(b*h₀^2)");
        FormulaPrinter.PrintMath(formula.Root!).Should().Be("M / (b × h₀²)");
        FormulaFraction fraction = FormulaPrinter.Layout(formula.Root!).Should().BeOfType<FormulaFraction>().Subject;
        fraction.Numerator.Should().BeOfType<FormulaAtom>().Which.Text.Should().Be("M");

        FormulaParser.Parse("2a + 1").Diagnostic.Should().Be(new FormulaDiagnostic(FormulaErrorCode.MissingOperator, new SourceSpan(1, 1)));
        FormulaParser.Parse("2a + 1").Diagnostic!.Value.Span.End.Should().Be(2);
    }

    [Fact]
    public void ASheetOfFormulas()
    {
        FormulaSheet sheet = FormulaSheet.Create([
            KeyValuePair.Create("As", FormulaParser.Parse("ξ × R_b × b × h₀ / R_s").Root!),
            KeyValuePair.Create("ξ", FormulaParser.Parse("1 - sqrt(1 - 2 × α_m)").Root!),
            KeyValuePair.Create("α_m", FormulaParser.Parse("M / (R_b × b × h₀^2)").Root!),
        ]).Sheet!;

        sheet.Names.Should().Equal("α_m", "ξ", "As");
        sheet.Inputs.Should().Equal("M", "R_b", "b", "h₀", "R_s");
        sheet.UsedBy("ξ").Should().Equal("As");

        FormulaSheetError cycle = FormulaSheet.Create([
            KeyValuePair.Create("a", FormulaParser.Parse("b + 1").Root!),
            KeyValuePair.Create("b", FormulaParser.Parse("2 × a").Root!),
        ]).Error!;
        cycle.Kind.Should().Be(FormulaSheetErrorKind.Cycle);
        cycle.Cycle.Should().Equal("a", "b");
    }

    [Fact]
    public void AVocabularyOfOnesOwn()
    {
        SyntaxSymbol beam = SyntaxSymbol.CreateName("beam(", SymbolKind.Function);
        SyntaxVocabulary vocabulary = SyntaxVocabulary.Standard.With(beam);

        ExpressionParser.Parse("2beam(3,4)", SyntaxContext.Calculate, vocabulary).Succeeded.Should().BeTrue();
        ExpressionParser.Parse("2beam(3,4)", SyntaxContext.Calculate).Succeeded.Should().BeFalse("the standard vocabulary has no beam(");
    }
}
