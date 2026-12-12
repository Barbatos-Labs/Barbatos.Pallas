// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Text;
using Barbatos.Pallas.Expressions.Tests.Support;
using CsCheck;

namespace Barbatos.Pallas.Expressions.Tests;

/// <summary>
/// The three printers of a formula (docs/FORMULAS.md §3): the canonical text, the text of mathematics with its notation
/// and substituted values, and the layout to draw.
/// </summary>
public sealed class FormulaPrinterTests
{
    public static TheoryData<string, string> Canonical => new()
    {
        { "a + b × c", "a+b*c" },
        { "a − b ÷ c", "a-b/c" },
        { "−x", "-x" },
        { "( a )", "(a)" },
        { "max( a , b ,c )", "max(a,b,c)" },
        { "007.50E+03", "7.50e3" },
        { "2.5e-3", "2.5e-3" },
        { "table( T , k )", "table(T,k)" },
        { "sum( L )", "sum(L)" },
        { "a ^ - b", "a^-b" },
        { "a - -b", "a--b" },
        { "h₀^2 / γ_f", "h₀^2/γ_f" },
        { "M/(b*h0^2)", "M/(b*h0^2)" },
    };

    public static TheoryData<string, string> Mathematics => new()
    {
        { "a+b", "a + b" },
        { "a-b", "a − b" },
        { "a*b", "a × b" },
        { "a/b", "a / b" },
        { "-a", "−a" },
        { "h0^2", "h0²" },
        { "x^-1", "x⁻¹" },
        { "x^12", "x¹²" },
        { "x^0.5", "x^0.5" },
        { "x^(1/3)", "x^(1 / 3)" },
        { "x^n", "x^n" },
        { "x^-n", "x^−n" },
        { "1e6", "10⁶" },
        { "2.5e-3", "2.5 × 10⁻³" },
        { "1.0e3", "1.0 × 10³" },
        { "abs(a-b)", "|a − b|" },
        { "abs((a-b))", "|a − b|" },
        { "sqrt(a)", "√(a)" },
        { "sqrt((a+b))", "√(a + b)" },
        { "max(a,b,c)", "max(a, b, c)" },
        { "sum(L)", "Σ L" },
        { "table(T,k)", "T[k]" },
        { "sin(x)", "sin(x)" },
        { "(a+b)*c", "(a + b) × c" },
        { "M/(b*h0^2)", "M / (b × h0²)" },
    };

    // A value written in place of a name next to an operator goes in parentheses when it is negative.
    public static TheoryData<string, string> Substituted => new()
    {
        { "a-b", "2 − (−3)" },
        { "b", "−3" },
        { "max(b, a)", "max(−3, 2)" },
        { "b^2", "(−3)²" },
        { "-b", "−(−3)" },
        { "a^b", "2^(−3)" },
        { "sqrt(b)", "√(−3)" },
        { "abs(b)", "|−3|" },
        { "sum(L)", "(1 + (−2))" },
        { "sum(E)", "0" },
        { "table(T,k)*a", "7.5 × 2" },
        { "a*table(N,k)", "2 × (−1)" },
        { "table(N,k)", "−1" },
        { "c+a", "c + 2" },
    };

    // A part the notation has a value for is written as that value, parentheses included, and fenced where it is negative
    // next to an operator; a whole exponent stays a superscript.
    public static TheoryData<string, string> Reduced => new()
    {
        { "(a+b)*c", "5 × c" },
        { "c*(a-b)", "c × (−1)" },
        { "c-(a-b)", "c − (−1)" },
        { "a-b", "−1" },
        { "max(a-b, c)", "max(−1, c)" },
        { "(a-b)^2", "(−1)²" },
        { "x^(a-b)", "x^(−1)" },
        { "-(a-b)", "−(−1)" },
        { "c*-(a+b)", "c × (−5)" },
        { "sqrt(x)+1", "3 + 1" },
        { "sqrt((a-b))", "√(−1)" },
        { "abs(a-b)", "|−1|" },
        { "(x*y)+1", "(6) + 1" },
        { "x^2*y", "x² × y" },
    };

    public static TheoryData<string, string> Layouts => new()
    {
        { "a", "Symbol(a)" },
        { "2", "Number(2)" },
        { "a+b", "Row[Symbol(a), Operator( + ), Symbol(b)]" },
        { "a+b+c", "Row[Symbol(a), Operator( + ), Symbol(b), Operator( + ), Symbol(c)]" },
        { "a-b", "Row[Symbol(a), Operator( − ), Symbol(b)]" },
        { "a*b", "Row[Symbol(a), Operator( × ), Symbol(b)]" },
        { "a/b", "Fraction[Symbol(a) | Symbol(b)]" },
        { "(a+b)/c", "Fraction[Row[Symbol(a), Operator( + ), Symbol(b)] | Symbol(c)]" },
        { "a/(b*c)", "Fraction[Symbol(a) | Row[Symbol(b), Operator( × ), Symbol(c)]]" },
        { "x^2", "Power[Symbol(x) ^ Number(2)]" },
        { "x^(a/b)", "Power[Symbol(x) ^ Row[Symbol(a), Operator(/), Symbol(b)]]" },
        { "(a+b)^2", "Power[Fence[( Row[Symbol(a), Operator( + ), Symbol(b)] )] ^ Number(2)]" },
        { "sqrt(a+b)", "Root[Row[Symbol(a), Operator( + ), Symbol(b)]]" },
        { "sqrt((a))", "Root[Symbol(a)]" },
        { "abs(a)", "Fence[| Symbol(a) |]" },
        { "max(a,b)", "Row[Word(max), Fence[( Row[Symbol(a), Separator(, ), Symbol(b)] )]]" },
        { "sin(x)", "Row[Word(sin), Fence[( Symbol(x) )]]" },
        { "-a", "Row[Operator(−), Symbol(a)]" },
        { "a*-b", "Row[Symbol(a), Operator( × ), Operator(−), Symbol(b)]" },
        { "1e6", "Power[Number(10) ^ Number(6)]" },
        { "2e-3", "Row[Number(2), Operator( × ), Power[Number(10) ^ Row[Operator(−), Number(3)]]]" },
        { "sum(L)", "Row[Operator(Σ ), Symbol(L)]" },
        { "table(T,k)", "Symbol(T[k])" },
        { "(a)", "Fence[( Symbol(a) )]" },
        { "a*(b+c)", "Row[Symbol(a), Operator( × ), Fence[( Row[Symbol(b), Operator( + ), Symbol(c)] )]]" },
    };

    public static TheoryData<string, string> SubstitutedLayouts => new()
    {
        { "b", "Value(−3)" },
        { "a-b", "Row[Value(2), Operator( − ), Fence[( Value(−3) )]]" },
        { "sum(L)", "Fence[( Row[Value(1), Operator( + ), Fence[( Value(−2) )]] )]" },
        { "sum(E)", "Number(0)" },
        { "table(N,k)*a", "Row[Fence[( Value(−1) )], Operator( × ), Value(2)]" },
        { "a/b", "Fraction[Value(2) | Value(−3)]" },
    };

    public static TheoryData<string, string> ReducedLayouts => new()
    {
        { "(a+b)/c", "Fraction[Value(5) | Symbol(c)]" },
        { "c*(a-b)", "Row[Symbol(c), Operator( × ), Fence[( Value(−1) )]]" },
        { "x^(a-b)", "Power[Symbol(x) ^ Value(−1)]" },
        { "(a-b)^2", "Power[Fence[( Value(−1) )] ^ Number(2)]" },
        { "sqrt(x)", "Value(3)" },
        { "(x*y)+1", "Row[Fence[( Value(6) )], Operator( + ), Number(1)]" },
    };

    [Theory]
    [MemberData(nameof(Canonical))]
    public void Print_WritesOneTextPerTree(string text, string canonical)
    {
        FormulaNode formula = FormulaParser.Parse(text).Root!;

        FormulaPrinter.Print(formula).Should().Be(canonical);
        formula.ToString().Should().Be(canonical);
    }

    [Theory]
    [MemberData(nameof(Mathematics))]
    public void PrintMath_WritesTheNotationOfMathematics(string text, string expected)
    {
        FormulaPrinter.PrintMath(FormulaParser.Parse(text).Root!).Should().Be(expected);
    }

    [Theory]
    [MemberData(nameof(Substituted))]
    public void PrintMath_WritesTheValuesANotationGives_InPlaceOfTheNames(string text, string expected)
    {
        FormulaPrinter.PrintMath(FormulaParser.Parse(text).Root!, new Substitution()).Should().Be(expected);
    }

    [Theory]
    [MemberData(nameof(Reduced))]
    public void PrintMath_WritesTheValuesANotationGives_InPlaceOfTheParts(string text, string expected)
    {
        FormulaPrinter.PrintMath(FormulaParser.Parse(text).Root!, new Reduction()).Should().Be(expected);
    }

    [Fact]
    public void PrintMath_WritesNamesNumbersTablesAndSeparators_AsTheNotationSays()
    {
        Engineering notation = new();

        FormulaPrinter.PrintMath(FormulaParser.Parse("max(h0, 0.5*gamma_f)").Root!, notation).Should().Be("max(h₀; 0,5 × γf)");
        FormulaPrinter.PrintMath(FormulaParser.Parse("table(T, k) + sum(L)").Root!, notation).Should().Be("T(k) + Σ L");
        FormulaPrinter.PrintMath(FormulaParser.Parse("2.5e-3").Root!, notation).Should().Be("2,5 × 10⁻³");
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void Layout_DrawsQuotientsPowersAndRoots(string text, string expected)
    {
        Dump(FormulaPrinter.Layout(FormulaParser.Parse(text).Root!)).Should().Be(expected);
    }

    [Theory]
    [MemberData(nameof(SubstitutedLayouts))]
    public void Layout_DrawsTheValuesANotationGives(string text, string expected)
    {
        Dump(FormulaPrinter.Layout(FormulaParser.Parse(text).Root!, new Substitution())).Should().Be(expected);
    }

    [Theory]
    [MemberData(nameof(ReducedLayouts))]
    public void Layout_DrawsTheValuesANotationGives_InPlaceOfTheParts(string text, string expected)
    {
        Dump(FormulaPrinter.Layout(FormulaParser.Parse(text).Root!, new Reduction())).Should().Be(expected);
    }

    [Fact]
    public void Layout_UsesTheNotation()
    {
        string layout = Dump(FormulaPrinter.Layout(FormulaParser.Parse("max(h0, 0.5)").Root!, new Engineering()));

        layout.Should().Be("Row[Word(max), Fence[( Row[Symbol(h₀), Separator(; ), Number(0,5)] )]]");
    }

    [Fact]
    public void ThePrinters_RefuseNull()
    {
        Action print = () => FormulaPrinter.Print(null!);
        Action printMath = () => FormulaPrinter.PrintMath(null!);
        Action layout = () => FormulaPrinter.Layout(null!);

        print.Should().Throw<ArgumentNullException>().WithParameterName("formula");
        printMath.Should().Throw<ArgumentNullException>().WithParameterName("formula");
        layout.Should().Throw<ArgumentNullException>().WithParameterName("formula");
    }

    [Fact]
    public void TheDefaultNotation_WritesNamesAndNumbersAsWritten_AndKnowsNoValue()
    {
        FormulaCall table = (FormulaCall)FormulaParser.Parse("table(T, k)").Root!;
        FormulaName name = (FormulaName)table.Arguments[0];
        FormulaNotation notation = FormulaNotation.Default;

        notation.ArgumentSeparator.Should().Be(", ");
        notation.Symbol(name).Should().Be("T");
        notation.Table(name, (FormulaName)table.Arguments[1]).Should().Be("T[k]");
        notation.Number((FormulaNumber)FormulaParser.Parse("007.50e2").Root!).Should().Be("7.50");
        notation.ValueOf(name).Should().BeNull();
        notation.ValuesOf(name).Should().BeNull();
        notation.RowOf(name, name).Should().BeNull();
        notation.ResultOf(table).Should().BeNull();
        notation.ResultOf(name).Should().BeNull();
    }

    [Fact]
    public void TheDefaultNotation_RefusesNull()
    {
        FormulaName name = (FormulaName)FormulaParser.Parse("a").Root!;
        FormulaNotation notation = FormulaNotation.Default;

        ((Action)(() => notation.Symbol(null!))).Should().Throw<ArgumentNullException>().WithParameterName("name");
        ((Action)(() => notation.Table(null!, name))).Should().Throw<ArgumentNullException>().WithParameterName("table");
        ((Action)(() => notation.Table(name, null!))).Should().Throw<ArgumentNullException>().WithParameterName("key");
        ((Action)(() => notation.Number(null!))).Should().Throw<ArgumentNullException>().WithParameterName("number");
        ((Action)(() => notation.ValueOf(null!))).Should().Throw<ArgumentNullException>().WithParameterName("name");
        ((Action)(() => notation.ValuesOf(null!))).Should().Throw<ArgumentNullException>().WithParameterName("list");
        ((Action)(() => notation.RowOf(null!, name))).Should().Throw<ArgumentNullException>().WithParameterName("table");
        ((Action)(() => notation.RowOf(name, null!))).Should().Throw<ArgumentNullException>().WithParameterName("key");
        ((Action)(() => notation.ResultOf(null!))).Should().Throw<ArgumentNullException>().WithParameterName("part");
    }

    [Fact]
    public void AValueText_IsItsTextAndItsSign()
    {
        FormulaValueText value = new("−3 kN", isNegative: true);

        value.Text.Should().Be("−3 kN");
        value.IsNegative.Should().BeTrue();
        value.ToString().Should().Be("−3 kN");
        ((Action)(() => _ = new FormulaValueText(null!, isNegative: false))).Should().Throw<ArgumentNullException>().WithParameterName("text");
    }

    [Fact]
    public void EveryFormula_PrintsAndLaysOut_WithRowsThatHoldNoRow()
    {
        FormulaTexts.Formula.Sample(text =>
        {
            FormulaNode formula = FormulaParser.Parse(text).Root!;
            return FormulaPrinter.PrintMath(formula).Length > 0
                && FormulaPrinter.PrintMath(formula, new Substitution()).Length > 0
                && FormulaPrinter.PrintMath(formula, new OddParts()).Length > 0
                && IsFlat(FormulaPrinter.Layout(formula))
                && IsFlat(FormulaPrinter.Layout(formula, new Substitution()))
                && IsFlat(FormulaPrinter.Layout(formula, new OddParts()));
        }, iter: 1_000, print: text => $"\"{text}\"");
    }

    private static bool IsFlat(FormulaLayout layout) => layout switch
    {
        FormulaAtom atom => atom.Text.Length > 0,
        FormulaRow row => row.Items.Length >= 2 && row.Items.All(item => item is not FormulaRow && IsFlat(item)),
        FormulaFraction fraction => IsFlat(fraction.Numerator) && IsFlat(fraction.Denominator),
        FormulaPower power => IsFlat(power.Base) && IsFlat(power.Exponent),
        FormulaRoot root => IsFlat(root.Radicand),
        FormulaFence fence => fence.Open.Length > 0 && fence.Close.Length > 0 && IsFlat(fence.Inner),
        _ => false,
    };

    private static string Dump(FormulaLayout layout)
    {
        StringBuilder text = new();
        Append(layout, text);
        return text.ToString();
    }

    private static void Append(FormulaLayout layout, StringBuilder text)
    {
        switch (layout)
        {
            case FormulaAtom atom:
                text.Append(atom.Kind).Append('(').Append(atom.Text).Append(')');
                break;
            case FormulaRow row:
                text.Append("Row[");
                for (int index = 0; index < row.Items.Length; index++)
                {
                    if (index > 0)
                    {
                        text.Append(", ");
                    }

                    Append(row.Items[index], text);
                }

                text.Append(']');
                break;
            case FormulaFraction fraction:
                text.Append("Fraction[");
                Append(fraction.Numerator, text);
                text.Append(" | ");
                Append(fraction.Denominator, text);
                text.Append(']');
                break;
            case FormulaPower power:
                text.Append("Power[");
                Append(power.Base, text);
                text.Append(" ^ ");
                Append(power.Exponent, text);
                text.Append(']');
                break;
            case FormulaRoot root:
                text.Append("Root[");
                Append(root.Radicand, text);
                text.Append(']');
                break;
            case FormulaFence fence:
                text.Append("Fence[").Append(fence.Open).Append(' ');
                Append(fence.Inner, text);
                text.Append(' ').Append(fence.Close).Append(']');
                break;
            default:
                throw new InvalidOperationException("A layout of an unknown kind: " + layout.GetType().Name);
        }
    }

    /// <summary>A notation as an engineering office writes: symbols with subscripts, a decimal comma, "; " between arguments.</summary>
    private sealed class Engineering : FormulaNotation
    {
        public override string ArgumentSeparator => "; ";

        public override string Symbol(FormulaName name) => name.Name switch
        {
            "h0" => "h₀",
            "gamma_f" => "γf",
            _ => base.Symbol(name),
        };

        public override string Table(FormulaName table, FormulaName key) => table.Name + "(" + key.Name + ")";

        public override string Number(FormulaNumber number) => number.Significand.Replace('.', ',');
    }

    /// <summary>Values for some parts, known by their canonical text: a + b is 5 and a − b is −1, with or without parentheses.</summary>
    private sealed class Reduction : FormulaNotation
    {
        public override FormulaValueText? ResultOf(FormulaNode part) => FormulaPrinter.Print(part) switch
        {
            "a+b" or "(a+b)" => new FormulaValueText("5", isNegative: false),
            "a-b" or "(a-b)" => new FormulaValueText("−1", isNegative: true),
            "-(a+b)" => new FormulaValueText("−5", isNegative: true),
            "sqrt(x)" => new FormulaValueText("3", isNegative: false),
            "x*y" => new FormulaValueText("6", isNegative: false),
            _ => null,
        };
    }

    /// <summary>A value of −1 for every part whose canonical text has an odd length: parts reduced anywhere in a tree.</summary>
    private sealed class OddParts : FormulaNotation
    {
        public override FormulaValueText? ResultOf(FormulaNode part) =>
            FormulaPrinter.Print(part).Length % 2 == 1 ? new FormulaValueText("−1", isNegative: true) : null;
    }

    /// <summary>Values for a, b, the lists L and E, and the tables T and N at k.</summary>
    private sealed class Substitution : FormulaNotation
    {
        public override FormulaValueText? ValueOf(FormulaName name) => name.Name switch
        {
            "a" => new FormulaValueText("2", isNegative: false),
            "b" => new FormulaValueText("−3", isNegative: true),
            _ => null,
        };

        public override IReadOnlyList<FormulaValueText>? ValuesOf(FormulaName list) => list.Name switch
        {
            "L" => [new FormulaValueText("1", isNegative: false), new FormulaValueText("−2", isNegative: true)],
            "E" => [],
            _ => null,
        };

        public override FormulaValueText? RowOf(FormulaName table, FormulaName key) => table.Name switch
        {
            "T" => new FormulaValueText("7.5", isNegative: false),
            "N" => new FormulaValueText("−1", isNegative: true),
            _ => null,
        };
    }
}
