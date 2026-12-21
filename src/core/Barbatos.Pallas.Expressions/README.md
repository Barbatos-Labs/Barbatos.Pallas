# Barbatos.Pallas.Expressions

Lexer, Pratt parser and abstract syntax tree for calculator expressions, following the operator precedence of a reference scientific calculator, with implicit multiplication, precise error spans, and linear and LaTeX printers; and a reader and printers for the formulas of design codes, with names of any length and no implicit multiplication.

> **Status: 1.0.** The API below is tested on .NET 8, 9 and 10, and it follows semantic versioning: an incompatible
> change waits for 2.0.
>
> **Not a package of its own.** It ships inside [Barbatos.Pallas.Engine](https://www.nuget.org/packages/Barbatos.Pallas.Engine),
> which carries its assembly: reference that package to use it.

Expressions are written in Canonical Linear Syntax, the calculator's LineI notation as plain Unicode text
([docs/LINEAR-SYNTAX.md](https://github.com/Barbatos-Labs/Barbatos.Pallas/blob/main/docs/LINEAR-SYNTAX.md)). The
library reads and writes expressions; it does not evaluate them, and it keeps numbers as the text that was typed.
Formulas, the expressions a design code or a calculation sheet writes, have a language of their own
([below](#formulas)), read and printed the same way.

## Parse

```csharp
using Barbatos.Pallas.Expressions;

ParseResult result = ExpressionParser.Parse("6÷2(1+2)", SyntaxContext.Calculate);

if (result.Succeeded)
{
    SyntaxNode tree = result.Root;             // 6 ÷ (2 × (1+2)): an omitted × binds tighter than ÷ (manual p. 29)
}
else
{
    SyntaxDiagnostic error = result.Diagnostic!.Value;
    // error.Code is a SyntaxErrorCode; error.Span is where the calculator would put the cursor.
}
```

Parsing never throws for bad input. It stops at the first error:

```csharp
ExpressionParser.Parse("2+", SyntaxContext.Calculate).Diagnostic;
// SyntaxDiagnostic { Code = MissingOperand, Span = SourceSpan { Start = 2, Length = 0, End = 2 } }
```

## The application decides what text means

```csharp
ExpressionParser.Parse("1F+b101", new SyntaxContext(CalculatorApp.BaseN));          // hexadecimal 1F plus binary 101
ExpressionParser.Parse("Sum(A1:B3)", new SyntaxContext(CalculatorApp.Spreadsheet)); // a cell range
ExpressionParser.Parse("2∠45", new SyntaxContext(CalculatorApp.Complex));           // polar form

// Relations are read only when Verify is on (manual p. 73).
ExpressionParser.Parse("1≤1<1+1", new SyntaxContext(CalculatorApp.Calculate, AllowRelations: true));
```

## Print

```csharp
SyntaxNode tree = ExpressionParser.Parse("sqrt(2)*pi", SyntaxContext.Calculate).Root!;

LinearPrinter.Print(tree, SyntaxContext.Calculate);   // "√(2)×π" - canonical spellings; parses back to the same tree
LatexPrinter.Print(tree);                              // @"\sqrt{2}\times \pi "
```

Compare trees by structure with `SyntaxEquivalence.AreEquivalent`, which looks through parentheses and ignores spans.

An editor that draws a line a symbol at a time, before it is a tree, draws a name the way a tree draws it:

```csharp
SyntaxSymbol avogadro = SyntaxVocabulary.Standard.Symbols.First(symbol => symbol.Text == "@N_A");

LatexPrinter.Print(avogadro);                          // "N_{A}" - as in a printed calculation
```

## Add names

A plugin function needs its name in the vocabulary, so that `beam(` is read as one token:

```csharp
SyntaxSymbol beam = SyntaxSymbol.CreateName("beam(", SymbolKind.Function);
SyntaxVocabulary vocabulary = SyntaxVocabulary.Standard.With(beam);

ExpressionParser.Parse("2beam(3,4)", SyntaxContext.Calculate, vocabulary);
```

## Formulas

A formula of a design code or an accounting policy is not calculator input: its names are the symbols the standard
prints, of any length and in any script - `γ_f`, `h₀`, `ρ_min` - and `2a` in it is a slip, not a product.
`FormulaParser` reads that language
([docs/FORMULAS.md](https://github.com/Barbatos-Labs/Barbatos.Pallas/blob/main/docs/FORMULAS.md)): the precedence
of mathematics, no implicit multiplication, a closed set of functions, `sum` of a list and `table` read by a key.

```csharp
FormulaParseResult formula = FormulaParser.Parse("M / (b × h₀^2)");

formula.Numbers;                                       // ["M", "b", "h₀"]: the names it needs, in order
FormulaPrinter.Print(formula.Root!);                   // "M/(b*h₀^2)": one text per tree, whatever the spacing
FormulaPrinter.PrintMath(formula.Root!);               // "M / (b × h₀²)"
FormulaPrinter.Layout(formula.Root!);                  // a FormulaFraction of M over b × h₀², to draw

FormulaParser.Parse("2a + 1").Diagnostic;
// FormulaDiagnostic { Code = MissingOperator, Span = SourceSpan { Start = 1, Length = 1, End = 2 } }
```

A `FormulaNotation` says how names, numbers and tables read - a symbol for a name, a decimal comma, `"; "` between
arguments - and can write values in place of names, or draw part of a symbol as a subscript, the `Ed` of `M_Ed`. Every
box of a layout knows the part of the formula it draws (`FormulaLayout.Node`), so that a view can mark the part an
error is about. Barbatos.Pallas.Engine evaluates the tree (`FormulaEvaluator`).

A chain of formulas that define names from one another is a `FormulaSheet`, which finds when it is made the order
they calculate in, the inputs they need, and a name defined twice or that needs its own value:

```csharp
FormulaSheet sheet = FormulaSheet.Create([
    KeyValuePair.Create("As", FormulaParser.Parse("ξ × R_b × b × h₀ / R_s").Root!),
    KeyValuePair.Create("ξ", FormulaParser.Parse("1 - sqrt(1 - 2 × α_m)").Root!),
    KeyValuePair.Create("α_m", FormulaParser.Parse("M / (R_b × b × h₀^2)").Root!),
]).Sheet!;

sheet.Names;                                           // ["α_m", "ξ", "As"]: each after the names it uses
sheet.Inputs;                                          // ["M", "R_b", "b", "h₀", "R_s"]
sheet.UsedBy("ξ");                                     // ["As"]: the formulas a change of ξ reaches

FormulaSheet.Create([
    KeyValuePair.Create("a", FormulaParser.Parse("b + 1").Root!),
    KeyValuePair.Create("b", FormulaParser.Parse("2 × a").Root!),
]).Error!.Cycle;                                       // ["a", "b"]: a needs b, which needs a
```

## Guarantees

- Lexing allocates nothing.
- Every printed tree parses back to an equivalent tree, checked with generated trees in seven application contexts.
- Arbitrary text never makes the parser throw or hang; nesting deeper than 128 levels is reported as a Stack ERROR.
- The canonical text of every formula reads back as the same tree, checked with generated formulas; arbitrary text
  never makes the formula parser throw, and a formula deeper than 256 levels is reported as `TooDeep`.
- The library has no dependencies and uses no binary floating point.

Part of [Barbatos.Pallas](https://github.com/Barbatos-Labs/Barbatos.Pallas), a precise scientific calculation
engine for .NET 8, 9 and 10 built on decimal, double and BigInteger.
