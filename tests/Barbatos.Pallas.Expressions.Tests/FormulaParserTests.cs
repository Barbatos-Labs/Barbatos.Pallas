// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using Barbatos.Pallas.Expressions.Tests.Support;
using CsCheck;

namespace Barbatos.Pallas.Expressions.Tests;

/// <summary>
/// The formula language of docs/FORMULAS.md §1-2: precedence as tree shapes, names as a standard prints them, numbers as
/// written, every error with its code and span, the depth limit, and arbitrary text never throwing.
/// </summary>
public sealed class FormulaParserTests
{
    // Every operation in parentheses, every group the author wrote in brackets.
    public static TheoryData<string, string> Precedence => new()
    {
        { "a+b*c", "(a+(b*c))" },
        { "a*b+c", "((a*b)+c)" },
        { "a-b-c", "((a-b)-c)" },
        { "a-b+c", "((a-b)+c)" },
        { "a/b/c", "((a/b)/c)" },
        { "a/b*c", "((a/b)*c)" },
        { "6/2*(1+2)", "((6/2)*[(1+2)])" },
        { "a^b^c", "(a^(b^c))" },
        { "a^b*c", "((a^b)*c)" },
        { "a*b^c", "(a*(b^c))" },
        { "-a^2", "(-(a^2))" },
        { "-a*b", "((-a)*b)" },
        { "a*-b", "(a*(-b))" },
        { "a--b", "(a-(-b))" },
        { "--a", "(-(-a))" },
        { "2^-1", "(2^(-1))" },
        { "a^-b^c", "(a^(-(b^c)))" },
        { "(a+b)^2", "([(a+b)]^2)" },
        { "-(a)", "(-[a])" },
        { "max(a+b, -c, d^2)", "max((a+b),(-c),(d^2))" },
        { "sqrt(a)^2", "(sqrt(a)^2)" },
        { "a × b ÷ c − d", "(((a*b)/c)-d)" },
        { "a·b⋅c", "((a*b)*c)" },
        { " a \t+\n b ", "(a+b)" },
        { "sum(L)*table(T, k)", "(sum(L:List)*table(T:Table,k:Key))" },
    };

    public static TheoryData<string, string, int, int?> Numbers => new()
    {
        { "0", "0", 0, null },
        { "000", "0", 0, null },
        { "0.5", "0.5", 1, null },
        { "007.50", "7.50", 2, null },
        { "1000", "1000", 0, null },
        { "2.5e-3", "2.5", 1, -3 },
        { "1E+6", "1", 0, 6 },
        { "0.0e0", "0.0", 1, 0 },
        { "12e-0", "12", 0, 0 },
    };

    public static TheoryData<string, FormulaErrorCode, int, int> Errors => new()
    {
        { "", FormulaErrorCode.Empty, 0, 0 },
        { "  \t", FormulaErrorCode.Empty, 0, 3 },
        { "a+", FormulaErrorCode.MissingOperand, 2, 0 },
        { "*b", FormulaErrorCode.MissingOperand, 0, 1 },
        { "()", FormulaErrorCode.MissingOperand, 1, 1 },
        { "max(a,)", FormulaErrorCode.MissingOperand, 6, 1 },
        { "-", FormulaErrorCode.MissingOperand, 1, 0 },
        { "a^", FormulaErrorCode.MissingOperand, 2, 0 },
        { "(a+*b", FormulaErrorCode.MissingOperand, 3, 1 },
        { "2a", FormulaErrorCode.MissingOperator, 1, 1 },
        { "2(a+b)", FormulaErrorCode.MissingOperator, 1, 1 },
        { "(a)(b)", FormulaErrorCode.MissingOperator, 3, 1 },
        { "a b", FormulaErrorCode.MissingOperator, 2, 1 },
        { "max(a b)", FormulaErrorCode.MissingOperator, 6, 1 },
        { "1e5x", FormulaErrorCode.MissingOperator, 3, 1 },
        { "a<b", FormulaErrorCode.UnexpectedCharacter, 1, 1 },
        { "a=b", FormulaErrorCode.UnexpectedCharacter, 1, 1 },
        { "a;b", FormulaErrorCode.UnexpectedCharacter, 1, 1 },
        { "$a", FormulaErrorCode.UnexpectedCharacter, 0, 1 },
        { "max(a;b)", FormulaErrorCode.UnexpectedCharacter, 5, 1 },
        { ".", FormulaErrorCode.UnexpectedCharacter, 0, 1 },
        { "x²", FormulaErrorCode.UnexpectedCharacter, 1, 1 },
        { "😀", FormulaErrorCode.UnexpectedCharacter, 0, 2 },
        { "a+\uD800", FormulaErrorCode.UnexpectedCharacter, 2, 1 },
        { "(a+b", FormulaErrorCode.MissingClosingParenthesis, 4, 0 },
        { "sqrt(a", FormulaErrorCode.MissingClosingParenthesis, 6, 0 },
        { "a+b)", FormulaErrorCode.UnmatchedClosingParenthesis, 3, 1 },
        { "0,5", FormulaErrorCode.MisplacedComma, 1, 1 },
        { "1.", FormulaErrorCode.InvalidNumber, 0, 2 },
        { ".5", FormulaErrorCode.InvalidNumber, 0, 2 },
        { "1.2.3", FormulaErrorCode.InvalidNumber, 3, 2 },
        { "1e", FormulaErrorCode.InvalidNumber, 0, 2 },
        { "1e+", FormulaErrorCode.InvalidNumber, 0, 3 },
        { "1e99999999999", FormulaErrorCode.InvalidNumber, 0, 13 },
        { "foo(x)", FormulaErrorCode.UnknownFunction, 0, 3 },
        { "k(a+b)", FormulaErrorCode.UnknownFunction, 0, 1 },
        { "Sqrt(x)", FormulaErrorCode.UnknownFunction, 0, 4 },
        { "sqrt", FormulaErrorCode.FunctionNotCalled, 0, 4 },
        { "2*sqrt+1", FormulaErrorCode.FunctionNotCalled, 2, 4 },
        { "sqrt(a,b)", FormulaErrorCode.WrongArgumentCount, 0, 9 },
        { "max(a)", FormulaErrorCode.WrongArgumentCount, 0, 6 },
        { "table(T)", FormulaErrorCode.WrongArgumentCount, 0, 8 },
        { "table(T,k,j)", FormulaErrorCode.WrongArgumentCount, 0, 12 },
        { "sum(L+1)", FormulaErrorCode.NameExpected, 4, 3 },
        { "sum(2)", FormulaErrorCode.NameExpected, 4, 1 },
        { "sum((L))", FormulaErrorCode.NameExpected, 4, 3 },
        { "table(T,1)", FormulaErrorCode.NameExpected, 8, 1 },
    };

    [Theory]
    [MemberData(nameof(Precedence))]
    public void Parse_ReadsTheStandardPrecedence(string text, string shape)
    {
        FormulaParseResult result = FormulaParser.Parse(text);

        result.Succeeded.Should().BeTrue();
        FormulaTexts.Shape(result.Root!).Should().Be(shape);
    }

    [Theory]
    [MemberData(nameof(Numbers))]
    public void Parse_KeepsANumberAsWritten(string text, string significand, int fractionDigits, int? exponent)
    {
        FormulaNumber number = FormulaParser.Parse(text).Root.Should().BeOfType<FormulaNumber>().Subject;

        number.Text.Should().Be(text);
        number.Significand.Should().Be(significand);
        number.FractionDigits.Should().Be(fractionDigits);
        number.Exponent.Should().Be(exponent);
        number.Span.Should().Be(new SourceSpan(0, text.Length));
    }

    [Theory]
    [MemberData(nameof(Errors))]
    public void Parse_ReportsTheFirstErrorWhereItIs(string text, FormulaErrorCode code, int start, int length)
    {
        FormulaParseResult result = FormulaParser.Parse(text);

        result.Succeeded.Should().BeFalse();
        result.Root.Should().BeNull();
        result.Diagnostic.Should().Be(new FormulaDiagnostic(code, new SourceSpan(start, length)));
        result.Numbers.Should().BeEmpty();
        result.Lists.Should().BeEmpty();
        result.Tables.Should().BeEmpty();
        result.Keys.Should().BeEmpty();
    }

    [Theory]
    [InlineData("γ_f*h₀ + x̄ - A′s/ρ_min", new[] { "γ_f", "h₀", "x̄", "A′s", "ρ_min" })]
    [InlineData("h0 + h₀ + x1_2 + _k", new[] { "h0", "h₀", "x1_2", "_k" })]
    [InlineData("a + A + a", new[] { "a", "A" })]
    [InlineData("b + a*b", new[] { "b", "a" })]
    [InlineData("e*E1 + sin1 + maxima", new[] { "e", "E1", "sin1", "maxima" })]
    public void Parse_ReadsNamesAsAStandardPrintsThem(string text, string[] names)
    {
        FormulaParseResult result = FormulaParser.Parse(text);

        result.Succeeded.Should().BeTrue();
        result.Numbers.Should().Equal(names);
    }

    [Fact]
    public void Parse_NormalizesTheTextToFormC_SoAnAccentIsOneLetterHoweverItWasTyped()
    {
        FormulaParseResult result = FormulaParser.Parse("é + 1");

        result.Text.Should().Be("é + 1");
        result.Numbers.Should().Equal("é");
        result.Root.Should().BeOfType<FormulaBinary>().Which.OperatorSpan.Should().Be(new SourceSpan(2, 1), "spans count in the normalized text");
    }

    [Fact]
    public void Parse_ListsTheNamesByRole_InTheOrderTheyFirstAppear()
    {
        FormulaParseResult result = FormulaParser.Parse("sum(L)/n + table(T, k)*n - sum(L) + table(U, k) + L");

        result.Numbers.Should().Equal("n", "L");
        result.Lists.Should().Equal("L");
        result.Tables.Should().Equal("T", "U");
        result.Keys.Should().Equal("k");
    }

    [Fact]
    public void Parse_GivesEachNodeTheSpanOfItsText()
    {
        FormulaBinary sum = FormulaParser.Parse("a + -(b)").Root.Should().BeOfType<FormulaBinary>().Subject;

        sum.Operator.Should().Be(FormulaOperator.Add);
        sum.Span.Should().Be(new SourceSpan(0, 8));
        sum.OperatorSpan.Should().Be(new SourceSpan(2, 1));
        sum.Left.Should().BeOfType<FormulaName>().Which.Span.Should().Be(new SourceSpan(0, 1));
        FormulaNegation negation = sum.Right.Should().BeOfType<FormulaNegation>().Subject;
        negation.Span.Should().Be(new SourceSpan(4, 4));
        FormulaGroup group = negation.Operand.Should().BeOfType<FormulaGroup>().Subject;
        group.Span.Should().Be(new SourceSpan(5, 3));
        group.Inner.Should().BeOfType<FormulaName>().Which.Name.Should().Be("b");

        FormulaCall call = FormulaParser.Parse("max(a, b) ").Root.Should().BeOfType<FormulaCall>().Subject;
        call.Function.Should().BeSameAs(FormulaFunction.Max);
        call.Span.Should().Be(new SourceSpan(0, 9));
        call.Arguments.Should().HaveCount(2);
    }

    [Fact]
    public void Parse_GivesTheArgumentsOfSumAndTableTheirRoles()
    {
        FormulaCall sum = (FormulaCall)FormulaParser.Parse("sum(L)").Root!;
        FormulaCall table = (FormulaCall)FormulaParser.Parse("table(T, k)").Root!;

        sum.Arguments[0].Should().BeOfType<FormulaName>().Which.Role.Should().Be(FormulaNameRole.List);
        table.Arguments.Select(argument => ((FormulaName)argument).Role).Should().Equal(FormulaNameRole.Table, FormulaNameRole.Key);
    }

    [Fact]
    public void Parse_RefusesNull()
    {
        Action parse = () => FormulaParser.Parse(null!);

        parse.Should().Throw<ArgumentNullException>().WithParameterName("text");
    }

    [Theory]
    [InlineData("(", "a", ")")]
    [InlineData("sqrt(", "a", ")")]
    [InlineData("-", "a", "")]
    [InlineData("a^", "a", "")]
    [InlineData("a+", "a", "")]
    public void Parse_HoldsATreeOfMaxDepthLevels_AndRefusesADeeperOne(string open, string middle, string close)
    {
        // A name is one level, and each repetition adds one: MaxDepth - 1 of them make a tree of MaxDepth levels.
        string Nested(int count) => string.Concat(Enumerable.Repeat(open, count)) + middle + string.Concat(Enumerable.Repeat(close, count));

        FormulaParser.Parse(Nested(FormulaParser.MaxDepth - 1)).Succeeded.Should().BeTrue();
        FormulaParseResult deeper = FormulaParser.Parse(Nested(FormulaParser.MaxDepth));
        deeper.Diagnostic!.Value.Code.Should().Be(FormulaErrorCode.TooDeep);
        deeper.Diagnostic!.Value.Span.End.Should().BeLessThanOrEqualTo(deeper.Text.Length);
    }

    [Theory]
    [InlineData("(", "a", ")")]
    [InlineData("-", "a", "")]
    [InlineData("a^", "a", "")]
    [InlineData("a*", "a", "")]
    public void Parse_RefusesAHundredThousandLevels_WithoutRunningOutOfStack(string open, string middle, string close)
    {
        string text = string.Concat(Enumerable.Repeat(open, 100_000)) + middle + string.Concat(Enumerable.Repeat(close, 100_000));

        FormulaParser.Parse(text).Diagnostic!.Value.Code.Should().Be(FormulaErrorCode.TooDeep);
    }

    [Fact]
    public void ASyntax_AllowsOnlyItsFunctions_AndReadsAnyOtherNameAsANumber()
    {
        FormulaSyntax syntax = new([FormulaFunction.Abs, FormulaFunction.Abs, FormulaFunction.Max]);

        syntax.Functions.Should().Equal(FormulaFunction.Abs, FormulaFunction.Max);
        FormulaParser.Parse("abs(x) + max(x, y)", syntax).Succeeded.Should().BeTrue();
        FormulaParser.Parse("sqrt(x)", syntax).Diagnostic!.Value.Code.Should().Be(FormulaErrorCode.UnknownFunction);
        FormulaParser.Parse("sqrt*x", syntax).Numbers.Should().Equal("sqrt", "x");
        FormulaParser.Parse("sqrt*x").Diagnostic!.Value.Code.Should().Be(FormulaErrorCode.FunctionNotCalled);
        FormulaParser.Parse("abs", new FormulaSyntax([])).Numbers.Should().Equal("abs");
    }

    [Fact]
    public void ASyntax_RefusesNullFunctions()
    {
        Action none = () => _ = new FormulaSyntax(null!);
        Action nullFunction = () => _ = new FormulaSyntax([FormulaFunction.Abs, null!]);

        none.Should().Throw<ArgumentNullException>().WithParameterName("functions");
        nullFunction.Should().Throw<ArgumentException>().WithParameterName("functions");
    }

    [Fact]
    public void TheStandardSyntax_HasTheSeventeenFunctionsOfTheLanguage()
    {
        FormulaSyntax.Standard.Functions.Select(function => function.Name).Should().Equal(
            "abs", "sqrt", "min", "max", "floor", "ceil", "sum", "table", "exp", "ln", "log", "sin", "cos", "tan", "asin", "acos", "atan");
        FormulaSyntax.Standard.Functions.Should().Equal(
            FormulaFunction.Abs, FormulaFunction.Sqrt, FormulaFunction.Min, FormulaFunction.Max, FormulaFunction.Floor, FormulaFunction.Ceiling,
            FormulaFunction.Sum, FormulaFunction.Table, FormulaFunction.Exp, FormulaFunction.Ln, FormulaFunction.Log, FormulaFunction.Sin,
            FormulaFunction.Cos, FormulaFunction.Tan, FormulaFunction.Asin, FormulaFunction.Acos, FormulaFunction.Atan);
    }

    [Fact]
    public void AFunction_SaysHowManyArgumentsItTakes_AndWhatEachNames()
    {
        FormulaFunction.Min.MinimumArguments.Should().Be(2);
        FormulaFunction.Max.MaximumArguments.Should().Be(int.MaxValue);
        FormulaFunction.Table.MinimumArguments.Should().Be(2);
        FormulaFunction.Table.MaximumArguments.Should().Be(2);
        FormulaFunction.Sum.MinimumArguments.Should().Be(1);
        FormulaFunction.Sum.MaximumArguments.Should().Be(1);
        FormulaFunction.Sqrt.MinimumArguments.Should().Be(1);
        FormulaFunction.Atan.MaximumArguments.Should().Be(1);

        FormulaFunction.Sum.ArgumentRole(0).Should().Be(FormulaNameRole.List);
        FormulaFunction.Table.ArgumentRole(0).Should().Be(FormulaNameRole.Table);
        FormulaFunction.Table.ArgumentRole(1).Should().Be(FormulaNameRole.Key);
        FormulaFunction.Max.ArgumentRole(5).Should().Be(FormulaNameRole.Number);
        FormulaFunction.Ceiling.ToString().Should().Be("ceil");

        Action negative = () => FormulaFunction.Abs.ArgumentRole(-1);
        negative.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("index");
    }

    [Fact]
    public void ArbitraryText_ReadsOrFailsWithinTheText_AndATreeSurvivesPrinting()
    {
        char[] alphabet =
        [
            .. "0123456789.eE+-*/^(),×÷−·⋅ \t<=;$_′",
            .. "abhkLTxyzγδμ₀₁²",
            .. "sqrtmaxinbsuml",
            '́', '̄', '\uD83D', '\uDE00', '\uD800',
        ];

        Gen.OneOfConst(alphabet).Array[0, 40].Select(characters => new string(characters)).Sample(text =>
        {
            FormulaParseResult result = FormulaParser.Parse(text);
            if (!result.Succeeded)
            {
                SourceSpan span = result.Diagnostic!.Value.Span;
                return span.Start >= 0 && span.Length >= 0 && span.End <= result.Text.Length;
            }

            FormulaParseResult reread = FormulaParser.Parse(FormulaPrinter.Print(result.Root));
            return reread.Succeeded
                && FormulaTexts.Shape(reread.Root) == FormulaTexts.Shape(result.Root)
                && FormulaPrinter.PrintMath(result.Root).Length > 0
                && FormulaPrinter.Layout(result.Root) is not null;
        }, iter: 3_000, print: text => $"\"{text}\"");
    }

    [Fact]
    public void AFormulaAsAnAuthorWritesIt_Reads_AndItsCanonicalTextReadsAsTheSameTree()
    {
        FormulaTexts.Formula.Sample(text =>
        {
            FormulaParseResult result = FormulaParser.Parse(text);
            if (!result.Succeeded)
            {
                return false;
            }

            string canonical = FormulaPrinter.Print(result.Root);
            FormulaParseResult reread = FormulaParser.Parse(canonical);
            return reread.Succeeded
                && FormulaTexts.Shape(reread.Root) == FormulaTexts.Shape(result.Root)
                && FormulaPrinter.Print(reread.Root) == canonical;
        }, iter: 1_000, print: text => $"\"{text}\"");
    }
}
