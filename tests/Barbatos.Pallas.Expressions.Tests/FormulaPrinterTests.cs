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

    public static TheoryData<string, string, string> LayoutNodes => new()
    {
        { "default", "a+b", "Row@a+b[Symbol(a)@a, Operator( + )@a+b, Symbol(b)@b]" },
        { "default", "a*b*c", "Row@a*b*c[Symbol(a)@a, Operator( × )@a*b, Symbol(b)@b, Operator( × )@a*b*c, Symbol(c)@c]" },
        { "default", "(a+b)/c", "Fraction@(a+b)/c[Row@a+b[Symbol(a)@a, Operator( + )@a+b, Symbol(b)@b] | Symbol(c)@c]" },
        { "default", "-(a+b)", "Row@-(a+b)[Operator(−)@-(a+b), Fence@(a+b)[( Row@a+b[Symbol(a)@a, Operator( + )@a+b, Symbol(b)@b] )]]" },
        { "default", "2.5e3", "Row@2.5e3[Number(2.5)@2.5e3, Operator( × )@2.5e3, Power@2.5e3[Number(10)@2.5e3 ^ Number(3)@2.5e3]]" },
        { "default", "1e-6", "Power@1e-6[Number(10)@1e-6 ^ Row@1e-6[Operator(−)@1e-6, Number(6)@1e-6]]" },
        { "default", "max(a,b)", "Row@max(a,b)[Word(max)@max(a,b), Fence@max(a,b)[( Row@max(a,b)[Symbol(a)@a, Separator(, )@max(a,b), Symbol(b)@b] )]]" },
        { "default", "sqrt(x)", "Root@sqrt(x)[Symbol(x)@x]" },
        { "default", "abs(-x)", "Fence@abs(-x)[| Row@-x[Operator(−)@-x, Symbol(x)@x] |]" },
        { "default", "sum(L)", "Row@sum(L)[Operator(Σ )@sum(L), Symbol(L)@L]" },
        { "default", "table(T,k)", "Symbol(T[k])@table(T,k)" },
        { "default", "x^2", "Power@x^2[Symbol(x)@x ^ Number(2)@2]" },
        { "values", "a-b", "Row@a-b[Value(2)@a, Operator( − )@a-b, Fence@b[( Value(−3)@b )]]" },
        { "values", "sum(L)", "Fence@sum(L)[( Row@sum(L)[Value(1)@L, Operator( + )@sum(L), Fence@L[( Value(−2)@L )]] )]" },
        { "values", "sum(E)", "Number(0)@sum(E)" },
        { "values", "table(N,k)*a", "Row@table(N,k)*a[Fence@table(N,k)[( Value(−1)@table(N,k) )], Operator( × )@table(N,k)*a, Value(2)@a]" },
        { "reduced", "(a+b)/c", "Fraction@(a+b)/c[Value(5)@a+b | Symbol(c)@c]" },
        { "reduced", "c*(a-b)", "Row@c*(a-b)[Symbol(c)@c, Operator( × )@c*(a-b), Fence@(a-b)[( Value(−1)@(a-b) )]]" },
        { "drawn", "M_Ed/(b*h0^2)", "Fraction@M_Ed/(b*h0^2)[Row@M_Ed[Symbol(M)@M_Ed, Subscript(Ed)@M_Ed] | Row@b*h0^2[Symbol(b)@b, Operator( × )@b*h0^2, Power@h0^2[Row@h0[Symbol(h)@h0, Subscript(0)@h0] ^ Number(2)@2]]]" },
        { "drawn", "sum(Lst)", "Row@sum(Lst)[Operator(Σ )@sum(Lst), Symbol(L)@Lst, Subscript(st)@Lst]" },
        { "drawn", "A_s_prime + blank + nul", "Row@A_s_prime+blank+nul[Symbol(A)@A_s_prime, Subscript(s)@A_s_prime, Symbol(′)@A_s_prime, Operator( + )@A_s_prime+blank, Symbol(blank)@blank, Operator( + )@A_s_prime+blank+nul, Symbol(nul)@nul]" },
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

    [Theory]
    [MemberData(nameof(LayoutNodes))]
    public void Layout_GivesEveryBoxThePartItDraws(string notation, string text, string expected)
    {
        FormulaNotation with = notation switch
        {
            "values" => new Substitution(),
            "reduced" => new Reduction(),
            "drawn" => new Drawn(),
            _ => FormulaNotation.Default,
        };

        DumpNodes(FormulaPrinter.Layout(FormulaParser.Parse(text).Root!, with)).Should().Be(expected);
    }

    [Fact]
    public void Layout_DrawsASymbolInTheRunsTheNotationGives_AndPrintMathWritesItsSymbol()
    {
        FormulaNode formula = FormulaParser.Parse("M_Ed/(b*h0^2)").Root!;

        Dump(FormulaPrinter.Layout(formula, new Drawn())).Should().Be(
            "Fraction[Row[Symbol(M), Subscript(Ed)] | Row[Symbol(b), Operator( × ), Power[Row[Symbol(h), Subscript(0)] ^ Number(2)]]]");
        FormulaPrinter.PrintMath(formula, new Drawn()).Should().Be("M_Ed / (b × h0²)", "the text is the symbol's");
        Dump(FormulaPrinter.Layout(FormulaParser.Parse("h0 - nul").Root!, new Drawn())).Should().Be(
            "Row[Symbol(h), Subscript(0), Operator( − ), Symbol(nul)]",
            "a run without text is no run, and a name with no run is drawn as its symbol");
    }

    [Fact]
    public void ARunOfASymbol_IsItsTextAndWhetherItIsLowered()
    {
        FormulaSymbolPart part = new("Ed", IsSubscript: true);

        part.Text.Should().Be("Ed");
        part.IsSubscript.Should().BeTrue();
        part.Should().Be(new FormulaSymbolPart("Ed", IsSubscript: true));
        part.Should().NotBe(part with { IsSubscript = false });
    }

    [Fact]
    public void EveryFormula_LaysOut_InBoxesOfItsOwnParts_EachWithinTheBoxThatHoldsIt()
    {
        FormulaTexts.Formula.Sample(text =>
        {
            FormulaNode formula = FormulaParser.Parse(text).Root!;
            HashSet<FormulaNode> parts = [.. FormulaTree.Nodes(formula)];
            return new FormulaNotation[] { FormulaNotation.Default, new Substitution(), new OddParts(), new Drawn() }.All(notation =>
            {
                FormulaLayout layout = FormulaPrinter.Layout(formula, notation);
                return ReferenceEquals(layout.Node, formula) && Within(layout, parts);
            });
        }, iter: 500, print: text => $"\"{text}\"");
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
        notation.DrawnSymbol(name).Should().BeNull();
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
        ((Action)(() => notation.DrawnSymbol(null!))).Should().Throw<ArgumentNullException>().WithParameterName("name");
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

    // Every box draws a part of the formula, within the part of the box that holds it.
    private static bool Within(FormulaLayout layout, HashSet<FormulaNode> parts)
    {
        IEnumerable<FormulaLayout> children = layout switch
        {
            FormulaRow row => row.Items,
            FormulaFraction fraction => [fraction.Numerator, fraction.Denominator],
            FormulaPower power => [power.Base, power.Exponent],
            FormulaRoot root => [root.Radicand],
            FormulaFence fence => [fence.Inner],
            _ => [],
        };

        return parts.Contains(layout.Node)
            && children.All(child => layout.Node.Span.Contains(child.Node.Span) && Within(child, parts));
    }

    // The layout as Dump writes it, each box followed by the canonical text of the part it draws.
    private static string DumpNodes(FormulaLayout layout)
    {
        string node = "@" + FormulaPrinter.Print(layout.Node);
        return layout switch
        {
            FormulaAtom atom => $"{atom.Kind}({atom.Text}){node}",
            FormulaRow row => $"Row{node}[{string.Join(", ", row.Items.Select(DumpNodes))}]",
            FormulaFraction fraction => $"Fraction{node}[{DumpNodes(fraction.Numerator)} | {DumpNodes(fraction.Denominator)}]",
            FormulaPower power => $"Power{node}[{DumpNodes(power.Base)} ^ {DumpNodes(power.Exponent)}]",
            FormulaRoot root => $"Root{node}[{DumpNodes(root.Radicand)}]",
            FormulaFence fence => $"Fence{node}[{fence.Open} {DumpNodes(fence.Inner)} {fence.Close}]",
            _ => throw new InvalidOperationException("A layout of an unknown kind: " + layout.GetType().Name),
        };
    }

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

    /// <summary>Symbols drawn in runs, as a standard sets them: h₀, M with Ed lowered, A with s lowered and a prime after it.</summary>
    private sealed class Drawn : FormulaNotation
    {
        public override IReadOnlyList<FormulaSymbolPart>? DrawnSymbol(FormulaName name) => name.Name switch
        {
            "h0" => [new("h", IsSubscript: false), new("0", IsSubscript: true)],
            "M_Ed" => [new("M", IsSubscript: false), new("Ed", IsSubscript: true)],
            "Lst" => [new("L", IsSubscript: false), new("st", IsSubscript: true)],
            "A_s_prime" => [new("A", IsSubscript: false), new("s", IsSubscript: true), new("′", IsSubscript: false)],
            "blank" => [new(string.Empty, IsSubscript: false), new(string.Empty, IsSubscript: true)],
            "nul" => [default],
            _ => null,
        };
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
