# Barbatos.Pallas.Engine

The Barbatos.Pallas calculation engine: binding, a function and constant plugin registry, compiled evaluation, calculator memory and sessions, result formatting, calculus, Verify, Base-N, matrices, vectors, statistics, distributions, equations, inequalities and ratios, and the formulas of design codes, calculated by the same precision rule.

> **Status: 1.0.** The API below is tested on .NET 8, 9 and 10, and it follows semantic versioning: an incompatible
> change waits for 2.0.

## Installing

```bash
dotnet add package Barbatos.Pallas.Engine
```

The package has no dependencies. It carries the libraries the engine is built on, each an assembly and a namespace of
its own, whose public types can be used directly: `Barbatos.Pallas.Expressions` (the lexer, the parser and the linear
and LaTeX printers, and the reader and printers of formulas), `Barbatos.Pallas.Numerics`,
`Barbatos.Pallas.LinearAlgebra`, `Barbatos.Pallas.Statistics` and `Barbatos.Pallas.Solvers`. The reference data -
CODATA constants, NIST unit conversions, CIAAW atomic weights - the spreadsheet and function graphing come with
[Barbatos.Pallas.DependencyInjection](https://www.nuget.org/packages/Barbatos.Pallas.DependencyInjection), which
depends on this package.

## One calculation

```csharp
using Barbatos.Pallas.Engine;

PallasEngine engine = PallasEngineBuilder.CreateDefault().Build();
CalculatorSession session = engine.CreateSession();          // Calculate, Standard profile

session.Calculate("2⌟3+1⌟1⌟2").Display.Text;                 // "13⌟6"
session.Calculate("√(2)×3").Display.Text;                    // "3√(2)"
session.Calculate("10√(2)+15×3√(3)").Display.Text;           // "45√(3)+10√(2)"
session.Calculate("d/dx(x³,0.1)").Result.ToDecimal();        // exactly 0.03
session.Calculate("0.1+0.2").Result.ToDecimal();             // exactly 0.3
```

Input is [Canonical Linear Syntax](https://github.com/Barbatos-Labs/Barbatos.Pallas/blob/main/docs/LINEAR-SYNTAX.md),
the one text form of an expression. A calculation answers with a value or a `CalcError`: the kind the calculator
shows and the span it would place the cursor at. Nothing throws for bad input.

```csharp
Calculation calculation = session.Calculate("14÷0×2");
calculation.Succeeded;              // false
calculation.Error!.Value.Kind;      // CalcErrorKind.MathError
calculation.Error!.Value.Span;      // (0, 4), the division
```

## Values

A `Value` holds a real number as `decimal` or `double`, a complex number, a 32-bit Base-N integer, or a matrix or
vector of real numbers, following the
precision rule of
[docs/PRECISION.md](https://github.com/Barbatos-Labs/Barbatos.Pallas/blob/main/docs/PRECISION.md) §3: decimal input
stays `decimal`, and a `double` result becomes a `decimal` of 15 significant digits unless its magnitude is below
10⁻¹⁴ or beyond 7.9×10²⁸.

A value computed exactly from square roots and π also remembers its exact form, so `√(2)×√(2)` is exactly 2 and
`π÷2` reaches the trigonometric functions as exactly `double.Pi / 2`.

## Settings, profiles and formatting

```csharp
session.Settings = session.Settings with
{
    AngleUnit = AngleUnit.Radian,
    NumberFormat = NumberFormat.Fix(3),
    InputOutput = InputOutput.MathIDecimalO,
};

Calculation result = session.Calculate("π÷6");
session.Format(result, FormatTarget.DecimalValue)!.Text;     // "0.524"
session.Format(result, FormatTarget.Standard)!.Text;         // "1⌟6π"
result.Display.Latex;                                        // LaTeX for copy and export
```

`CalculatorProfile.Standard` keeps the calculator's calculation range, function domains and display bounds;
`CalculatorProfile.Extended` reaches the range of `double` and shows wider forms.

## Memory, Verify and Base-N

```csharp
session.Calculate("3+5");
session.Store(MemoryVariable.A);                             // STO A
session.Calculate("A×10").Display.Text;                      // "80"
session.Define(DefinedFunction.F, "x²+1");
session.Calculate("f(5)").Display.Text;                      // "26"

session.Settings = session.Settings with { Verify = true };
session.Calculate("2²=2+2=4").IsTrue;                        // true

session.SwitchApp(CalculatorApp.BaseN);
session.Settings = session.Settings with { BaseMode = NumberBase.Bin };
session.Calculate("Not(1010)").Display.Text;                 // "11111111111111111111111111110101"
```

## Matrices and vectors

The Matrix and Vector applications hold MatA-MatD and VctA-VctD, and the last matrix or vector result in `MatAns`
or `VctAns`. Every entry is a `Value`, so it follows the precision rule and keeps its exact form. A determinant and an
inverse of `decimal` entries are exact: the matrix is eliminated without fractions on `BigInteger`
(Barbatos.Pallas.LinearAlgebra) and rounded once, so a singular matrix is never mistaken for an invertible one.

```csharp
session.SwitchApp(CalculatorApp.Matrix);
session.SetMatrix(MatrixVariable.MatA, new MatrixValue(new[,]
{
    { Value.FromDecimal(2m), Value.One },
    { Value.One, Value.One },
}));
session.Calculate("MatA⁻¹").Display.Text;                    // "[[1, -1], [-1, 2]]"
session.Calculate("Det(MatA)").Display.Text;                 // "1"

session.SwitchApp(CalculatorApp.Vector);
session.SetVector(VectorVariable.VctA, new VectorValue(Value.FromDecimal(3m), Value.FromDecimal(4m)));
session.Calculate("Abs(VctA)").Display.Text;                 // "5"
session.Calculate("UnitV(VctA)").Display.Text;               // "[0.6, 0.8]"
```

The `Standard` profile holds matrices up to 4×4 and vectors of 2 or 3 dimensions; the `Extended` profile up to 64.

## Statistics

The Statistics application calculates from `StatisticsData`: x values, or (x, y) pairs, with an optional frequency
column. Its statistic variables are names in the input, as on the calculator's Statistics Calc screen. Sums, means,
variances and the linear and quadratic regressions are exact (Barbatos.Pallas.Statistics) and rounded once, and a
statistic result is displayed as a decimal.

```csharp
session.SwitchApp(CalculatorApp.Statistics);
session.SetStatisticsData(new StatisticsData(
    x: [Value.FromDecimal(1m), Value.FromDecimal(2m), Value.FromDecimal(3m)],
    frequencies: [Value.FromDecimal(1m), Value.FromDecimal(2m), Value.FromDecimal(1m)]));
session.Calculate("x̄").Display.Text;                         // "2"
session.Calculate("σx").Display.Text;                        // "0.7071067812"
session.Calculate("P(3▶t)").Display.Text;                    // "0.9213503965", the normal distribution

session.SetStatisticsData(new StatisticsData(
    [Value.FromDecimal(1m), Value.FromDecimal(2m), Value.FromDecimal(3m)],
    [Value.FromDecimal(6m), Value.FromDecimal(12m), Value.FromDecimal(24m)]));
session.Regression = RegressionModel.ExponentialAB;          // y = a·b^x
session.Calculate("b").Display.Text;                         // "2"
session.Calculate("4ŷ").Display.Text;                        // "48"
```

The `Standard` profile holds 160, 80 or 53 rows of one, two or three columns; the `Extended` profile 10,000.

## Distributions

The Distribution application is a form: a calculation type and its parameters. A binomial probability is exact, rounded
once; the normal distribution and the Poisson probability are accurate to the last digits of `double`.

```csharp
session.SwitchApp(CalculatorApp.Distribution);
DistributionParameters parameters = new() { Trials = Value.FromDecimal(5m), Probability = Value.FromDecimal(0.5m) };

// The List input method: one result per x, and Ans unchanged.
session.CalculateDistribution(DistributionKind.BinomialCD, parameters,
    [Value.FromDecimal(2m), Value.FromDecimal(3m)]);           // "0.5", "0.8125"

// The Variable input method: the result goes to Ans.
session.CalculateDistribution(DistributionKind.NormalPD, new DistributionParameters
{
    X = Value.FromDecimal(36m), Mean = Value.FromDecimal(35m), StandardDeviation = Value.FromDecimal(2m),
}).Display.Text;                                             // "0.1760326634"
```

A parameter outside its domain is a Math ERROR of that calculation, and a binomial too long for the budget is a Time Out.

## Equations, inequalities and ratios

Simultaneous equations and polynomials are solved exactly wherever they can be: a system is eliminated without
fractions, and a polynomial keeps the exact form of its roots wherever it factors over the rationals
(Barbatos.Pallas.Solvers). The Solver is Newton's method from an initial value, and reports Left − Right.

```csharp
static Value N(decimal number) => Value.FromDecimal(number);

session.SwitchApp(CalculatorApp.Equation);

// x − y + z = 2, x + y − z = 0, −x + y + z = 4: the rows of the augmented matrix.
Value[,] system = { { N(1), N(-1), N(1), N(2) }, { N(1), N(1), N(-1), N(0) }, { N(-1), N(1), N(1), N(4) } };
session.SolveSimultaneous(system).Unknowns.Select(unknown => unknown.Display.Text);   // "1", "2", "3" for x, y, z

// x² + 2x − 2, from the highest degree down: the roots are −1 ± √3 and the minimum is at (−1, −3).
PolynomialSolution quadratic = session.SolvePolynomial([N(1), N(2), N(-2)]);
quadratic.Roots[0].Real.Display.Text;                        // "-1+√(3)"
quadratic.Extrema[0].Y.Display.Text;                         // "-3"

// The Solver: the solution goes to the variable, and Left − Right comes back as the second result.
session.SetVariable(MemoryVariable.B, N(4));
Calculation solved = session.SolveEquation("x²-B²=0", MemoryVariable.X, N(1));
solved.Display.Text;                                         // "4", with Left − Right of 0

session.SwitchApp(CalculatorApp.Inequality);
session.SolveInequality([N(1), N(2), N(-3)], RelationOperator.GreaterOrEqual).Text;   // "x≤-3, 1≤x"

session.SwitchApp(CalculatorApp.Ratio);
session.SolveRatio(RatioForm.XInSecondRatio, N(3), N(8), N(12)).Display.Text;         // "9⌟2" for 3:8 = X:12
```

A polynomial with complex roots gives them as a real and an imaginary part, each with its own exact form
(`-3⌟4+√(23)⌟4i`), because a complex value holds two `double` numbers and cannot carry those forms. With Complex Roots
off, only the real roots are shown, and `SolutionOutcome.NoRealRoots` says there are none.

## Math Box

Dice Roll and Coin Toss throw one to three dice or coins up to 250 times; Same Result #1-#3 give the same attempts on
every copy of Pallas, as a class of calculators shows one result. A Number Line expression becomes a part of the x
axis, and the View-Window is fitted to the expressions or set by hand. The Circle's trigonometric values are
calculations of the session, so they keep their exact forms. An input out of range is a Range ERROR, as on p. 164.

```csharp
session.SwitchApp(CalculatorApp.MathBox);

Simulation roll = session.Simulate(SimulationKind.DiceRoll, 2, N(100), SameResult.First);
roll.Frequencies(SimulationTally.Sum).Sum(row => row.Frequency);                    // 100
session.Simulate(SimulationKind.CoinToss, 1, N(251)).Error!.Value.Kind;             // CalcErrorKind.RangeError

NumberLineAxis axis = NumberLine.Define(NumberLineForm.ToIncluded, N(-2), N(-0.5m)); // -2<x≤-0.5
(axis.LowerIncluded, axis.UpperIncluded);                                            // (false, true)
NumberLine.Fit([axis]).Scale;                                                        // 0.2

session.CircleAngle(CircleKind.UnitCircle, N(45)).Sine!.Display.Text;               // "√(2)⌟2"
session.Clock(3).Larger.Display.Text;                                                // "270"
```

## Compiled expressions

An expression in x that is calculated at many x - a graph, a table - is compiled once. It calculates exactly as the
session would with x holding the value, under the settings in effect when it was compiled, and stores nothing.
`TryEvaluate` hands back a `double` for drawing, `ValueOf` says what value an x given as a `double` becomes, and
`Derivative` compiles the exact derivative in x. What is the
same at every x, such as √(2π), is calculated once when the expression is compiled.

```csharp
CompiledExpression density = session.Compile("e^(−x^2÷2)÷√(2π)");

density.Evaluate(N(0)).Display.Text;                         // "0.3989422804"
density.TryEvaluate(1.5, out double y);                      // true, y ≈ 0.129517595665892
density.ValueOf(1e-100);                                     // 0: below the calculator's range
session.Compile("x^3").Derivative().Evaluate(N(0.1m)).Result; // 0.03, exactly
session.Compile("x=2").Error!.Value.Kind;                    // CalcErrorKind.SyntaxError: a relation is not an expression in x
```

## Spreadsheet cells and tables

The Spreadsheet application's grid is Barbatos.Pallas.Spreadsheet; the engine reads its cells. A formula of the
Spreadsheet application may name a cell (`A1`, `$A$1`) or a range through `Min(`, `Max(`, `Mean(` and `Sum(`, and the
values come from `CellValues`. `Evaluate` calculates without storing anything — no Ans, no history — which is how an
application calculates a cell or a table row on the user's behalf.

```csharp
CalculatorSession sheet = engine.CreateSession(CalculatorApp.Spreadsheet);
sheet.CellValues = address => Value.FromDecimal(address.Row + 1);   // A1 = 1, A2 = 2, …

sheet.Evaluate("A2+7").Display.Text;                         // "9"
sheet.Evaluate("Sum(A1:A4)").Display.Text;                   // "10"
sheet.Ans;                                                   // still 0: Evaluate stores nothing
```

## Formulas

The formulas of a design code or a calculation sheet - `M / (b × h₀²)`, `max(ρ, ρ_min)` - are not calculator input:
their names are the symbols a standard prints, and `FormulaParser` of Barbatos.Pallas.Expressions reads them with the
precedence of mathematics and no implicit multiplication
([docs/FORMULAS.md](https://github.com/Barbatos-Labs/Barbatos.Pallas/blob/main/docs/FORMULAS.md)).
`FormulaEvaluator` calculates one with the values bound to its names, by the arithmetic of the line: decimal input
stays decimal, a function on `double` gives 15 significant digits, and an error is a value with its kind and span.

```csharp
using Barbatos.Pallas.Expressions;

FormulaNode formula = FormulaParser.Parse("M / (b * h0^2)").Root!;
FormulaBindings values = new FormulaBindings().Number("M", 60m).Number("b", 0.22m).Number("h0", 0.36m);

FormulaEvaluator.Evaluate(formula, values).Value.ToDecimal();     // 2104.3771043771043771043771044, from decimals
FormulaPrinter.PrintMath(formula, new FormulaValueNotation(values, NumberFormat.Norm1));
                                                                  // "60 / (0.22 × 0.36²)", as a check shows it

FormulaResult failed = FormulaEvaluator.Evaluate(FormulaParser.Parse("M / (b - b)").Root!, values);
failed.Error!.Value.Kind;                                         // FormulaErrorKind.DivisionByZero
failed.Error!.Value.Span;                                         // (2, 1), the division
```

`sum(L)` adds up a list and `table(T, k)` reads the row of a table that a key picks (`FormulaBindings.List`, `Table`
and `Key`); a `double` is bound as `Value.FromDouble(x)`, where the precision rule applies. Two powers differ from the
line: `0^0` is 1, and a negative number has a real power only for a whole exponent.

`FormulaDimensions` checks the units of a formula before any value is known, from the unit kept beside each name and
read by `UnitDimensions`: a formula that adds a depth to an area, or gives a moment where its unit says a force, is an
error with its span. A number written in a sum is in the unit beside it, as codes write `h - 30` for a cover of 30 mm.

```csharp
UnitDimensions units = UnitDimensions.SI.With("T", "kN");         // T is the tonne-force here, not the tesla
Dictionary<string, string> unitOf = new() { ["M"] = "kN·m", ["b"] = "mm", ["h0"] = "mm", ["A_s"] = "mm²" };
QuantityDimension? DimensionOf(string name) =>
    unitOf.TryGetValue(name, out string? unit) && units.TryParse(unit, out QuantityDimension dimension) ? dimension : null;

units.TryParse("MPa", out QuantityDimension stress);
FormulaDimensions.Check(formula, DimensionOf, stress).Succeeded;  // true: kN·m / mm³ is a stress
FormulaDimensionError unlike = FormulaDimensions.Check(FormulaParser.Parse("h0 - A_s").Root!, DimensionOf).Error!.Value;
unlike.Kind;                                                      // FormulaDimensionErrorKind.Unlike
unlike.Span;                                                      // (5, 3), the area
unlike.Found.ToString();                                          // "L²", where "L" was expected
```

`FormulaEvaluator.Trace` keeps the value of every operation on the way to the result, with the stage at which a
calculation sheet writes it, the innermost first, and `FormulaStepNotation` prints the formula at any stage, so that a
checker can follow a long formula with a pocket calculator:

```csharp
FormulaNode xi = FormulaParser.Parse("1 - sqrt(1 - 2*am)").Root!;
FormulaBindings moment = new FormulaBindings().Number("am", 0.183m);
FormulaTrace trace = FormulaEvaluator.Trace(xi, moment);
FormulaValueNotation substituted = new(moment, NumberFormat.Norm1);

IEnumerable<string> stages = Enumerable.Range(0, trace.Stages).Select(stage => FormulaPrinter.PrintMath(xi,
    new FormulaStepNotation(trace.Steps.Where(step => step.Stage <= stage), NumberFormat.Fix(3), substituted)));
                                     // "1 − √(1 − 2 × 0.183)", "1 − √(1 − 0.366)", "1 − √(0.634)", "1 − 0.796"
trace.Result.Value.ToDecimal();      // 0.203758830504225, from the root as calculated, not as written
```

A calculation sheet is a chain of formulas, each defining a name from the names before it. `FormulaSheet` of
Barbatos.Pallas.Expressions orders them once, and `FormulaEvaluator.Calculate` calculates them one after another,
each value passed on as the engine holds it, so that a chain is as precise as one formula. A formula that fails is its
own error, a formula that uses its name fails at that use, and the rest is calculated. A calculation keeps a copy of
its inputs, so a view edits one set of bindings as the user types, and `Recalculate` calculates the sheet again with
them and names the values that changed, which are all it needs to draw again:

```csharp
FormulaSheet sheet = FormulaSheet.Create([
    KeyValuePair.Create("am", FormulaParser.Parse("M / (Rb*b*h0^2)").Root!),
    KeyValuePair.Create("xi", FormulaParser.Parse("1 - sqrt(1 - 2*am)").Root!),
    KeyValuePair.Create("As", FormulaParser.Parse("xi*Rb*b*h0/Rs").Root!),
]).Sheet!;
FormulaBindings section = new FormulaBindings()
    .Number("M", 150_000_000m).Number("Rb", 14.5m).Number("b", 220m).Number("h0", 360m).Number("Rs", 350m);

FormulaSheetCalculation calculation = FormulaEvaluator.Calculate(sheet, section);
calculation.ResultOf("As").Value.ToDecimal();   // 1562.52319269688 mm², 15 digits from the root on

FormulaSheetCalculation larger = calculation.Recalculate(section.Number("M", 250_000_000m));
larger.Changed;                                 // ["M", "am", "xi", "As"]
larger.ResultOf("xi").Error!.Value.Kind;        // FormulaErrorKind.OutOfDomain: 1 - 2*am is below 0
larger.ResultOf("As").Error!.Value.Kind;        // FormulaErrorKind.UncalculatedName, at the xi it uses
```

## Plugins and data

Scientific constants, unit conversions and atomic weights come from data sets, such as those of
`Barbatos.Pallas.Data`. A plugin function joins the vocabulary and is evaluated like a built-in one.

```csharp
public sealed class BeamDeflection : IMathFunction
{
    public FunctionSignature Signature { get; } = new("beam(", 2, 2);

    public EvalResult Invoke(ReadOnlySpan<Value> arguments, EvaluationContext context)
    {
        return arguments[0].ToDouble() < 0d
            ? EvalResult.Failure(CalcErrorKind.MathError)
            : Value.FromDecimal(arguments[0].ToDecimal() * arguments[1].ToDecimal());
    }
}

PallasEngine engine = PallasEngineBuilder.CreateDefault()
    .AddConstantSet(ConstantSets.Codata2022)      // Barbatos.Pallas.Data
    .AddUnitSet(UnitSets.NistSp811)
    .AddFunction(new BeamDeflection())
    .Build();
```

## Budget

Every calculation takes a `CancellationToken` and an `EngineBudget`. Exceeding either is a `TimeOut` error, never a
hang: `Σ`, `Π`, `∫` and `d/dx` count their evaluations.

Every public type and member of the package, with its signature, is in the
[API reference](https://github.com/Barbatos-Labs/Barbatos.Pallas/blob/main/src/core/Barbatos.Pallas.Engine/API-REFERENCE.md).

Part of [Barbatos.Pallas](https://github.com/Barbatos-Labs/Barbatos.Pallas), a precise scientific calculation
engine for .NET 8, 9 and 10 built on decimal, double and BigInteger.
