# Formulas

The formulas of design codes, calculation sheets and accounting policies - `M / (b × h₀²)`, `max(ρ, ρ_min)`,
`γ_f × G + γ_q × Q` - are a language of their own. `FormulaParser` reads it and `FormulaPrinter` prints it
(Barbatos.Pallas.Expressions); `FormulaEvaluator` calculates it with the values of its names (Barbatos.Pallas.Engine),
under the precision rule of [PRECISION.md](PRECISION.md).

It is not Canonical Linear Syntax ([LINEAR-SYNTAX.md](LINEAR-SYNTAX.md)), the text of the keys typed on the
calculator: there, variables are single letters, `2a` is a product, and `6÷2(1+2)` is 1 because a multiplication with
its sign left out binds tighter than `÷`. A formula is read as the standard it comes from prints it. A reading that
differs from its author's is a wrong result that no reviewer sees in the number, so a formula has names of any length,
no implicit multiplication, the precedence of mathematics, and a text that is read one way or refused.

- [1. The language](#1-the-language)
- [2. Errors](#2-errors)
- [3. Printing](#3-printing)
- [4. Evaluation](#4-evaluation)
- [5. Using formulas in an application](#5-using-formulas-in-an-application)

---

## 1. The language

1. **Read as written, or refused.** There is no implicit multiplication: `2a`, `2(a+b)` and `k(a+b)` are errors, not
   products, and the error says where the `*` is missing. The precedence is that of mathematics, which Python's `**`
   follows too: `^` before a sign, a sign before `*` and `/`, and those before `+` and `-`. A spreadsheet differs:
   there `-2^2` is 4; here, as in mathematics, it is −4.
2. **Names as a standard prints them**, of any length and in any script: `h0`, `h₀`, `γ_f`, `x̄`, `A′s`, `ρ_min`.
3. **Plain Unicode text, normalized to form C** before it is read. Spans index the normalized text,
   `FormulaParseResult.Text`.
4. **A closed set of functions** (below), which a `FormulaSyntax` can narrow.
5. **Numbers stay text** in the tree: their value is the engine's business (§4).
6. **The author's parentheses are kept** (`FormulaGroup`), needed or not, so a formula prints as it was written and has
   one canonical text (§3).
7. **The depth is bounded**: a tree of more than 256 levels (`FormulaParser.MaxDepth`) is `TooDeep`, so printing and
   evaluating by recursion stay within any thread's stack on every platform. 256 levels hold parentheses nested far
   beyond any design formula and a chain of 255 operators; a longer sum is `sum` of a list.

### Grammar

```text
expression := term (("+" | "-") term)*
term       := unary (("*" | "/") unary)*
unary      := "-" unary | power
power      := primary ("^" unary)?
primary    := number | name | call | "(" expression ")"
call       := function "(" argument ("," argument)* ")"
argument   := expression          for a number
            | name                for a list, a table or a key: the arguments of sum and table
number     := digits ("." digits)? (("e" | "E") ("+" | "-")? digits)?
name       := (letter | "_") (letter | digit | "_" | subscript digit | prime | combining mark)*
```

| Binds | Operators | Grouping | Examples |
|---|---|---|---|
| Tightest | `^` | Right to left; the exponent may carry a sign | `a^b^c` is `a^(b^c)`; `2^-1` is `2^(-1)`; `a^-b^c` is `a^(-(b^c))` |
| | `-` as a sign | | `-a^2` is `-(a^2)`; `--a` is `-(-a)`; `a*-b` is `a*(-b)` |
| | `*` `/` | Left to right | `a/b*c` is `(a/b)*c`; `6/2*(1+2)` is 9 |
| Loosest | `+` `-` | Left to right | `a-b+c` is `(a-b)+c` |

| Operator | Written | Also read |
|---|---|---|
| Sum | `+` | |
| Difference, sign | `-` | `−` (U+2212) |
| Product | `*` | `×` (U+00D7), `·` (U+00B7), `⋅` (U+22C5) |
| Quotient | `/` | `÷` (U+00F7) |
| Power | `^` | |

White space - spaces, tabs, line breaks - separates tokens and is otherwise ignored.

### Numbers

- A number has digits on both sides of its decimal point, which is `.`: `0.5`, never `.5` or `5.`. A power of ten may
  follow `e` or `E`, with a sign, as long as it fits in an `int`: `2.5e-3`, `1E+6`.
- A number has no sign: `-2` is the sign before the number 2, which is what makes `2^-1` and `a*-2` readable.
- A number has no grouping of digits and no decimal comma. `,` separates arguments, so `0,5` is `MisplacedComma`; a
  locale's decimal comma belongs to printing (§3) and to the application's input, never to a stored formula.
- A number keeps the digits it was written with: `0.50` has two decimals (`FormulaNumber.FractionDigits`) and prints
  as `0.50`, because the decimals an engineer writes say how precise a coefficient is.

### Names

- A name starts with a letter of any script or `_`, and goes on with letters, the digits `0`-`9`, `_`, the subscript
  digits `₀`-`₉` (U+2080-U+2089), the prime `′` (U+2032) and combining marks.
- A superscript is not part of a name: `x²` is `UnexpectedCharacter`, because `²` is a power. Write `x^2`.
- Names are case-sensitive, `M` is not `m`, and are compared after normalization: `é` typed as `e` and a combining
  acute accent is the name `é`.
- There are no constants. `pi` and `e` are names like any other, bound by the application (§4.1).

### Functions

| Function | Arguments | Value |
|---|---|---|
| `abs(x)` | 1 | The absolute value |
| `sqrt(x)` | 1 | The square root |
| `min(a, b, …)` | 2 or more | The least |
| `max(a, b, …)` | 2 or more | The greatest |
| `floor(x)` | 1 | The greatest integer not above x |
| `ceil(x)` | 1 | The least integer not below x |
| `exp(x)` | 1 | e raised to x |
| `ln(x)` | 1 | The natural logarithm |
| `log(x)` | 1 | The common logarithm, base 10 |
| `sin(x)`, `cos(x)`, `tan(x)` | 1 | Of an angle in radians |
| `asin(x)`, `acos(x)`, `atan(x)` | 1 | An angle in radians |
| `sum(L)` | The name of a list | The sum of the numbers bound to `L` |
| `table(T, k)` | The names of a table and a key | The number in the row of `T` whose key is the text bound to `k` |

- Function names are lower case and, like every name, case-sensitive: `Sqrt(x)` is `UnknownFunction`.
- `log` is base 10, as on the calculator and in design codes, where most programming languages' `log` is natural.
- Angles are in radians, as in every programming language: a formula has no angle setting to depend on. An angle in
  degrees is multiplied by `pi/180`, with `pi` bound by the application.
- `sum` and `table` take names, not expressions (`NameExpected`): a list or a table is data the application binds, not
  something a formula computes.

A name has the role its place gives it (`FormulaNameRole`): a **number** wherever an expression goes, a **list** in
`sum`, a **table** and a **key** in `table`. `FormulaParseResult.Numbers`, `Lists`, `Tables` and `Keys` give the names
of each role, each once, in the order they first appear. They are what an application checks a formula against when it
loads it - each number an input, a constant or the result of an earlier formula - before any value exists. The roles
are bound apart: binding `L` as a list does not bind it as a number.

`FormulaSyntax.Standard` allows all seventeen functions; an application that allows fewer builds its own
`FormulaSyntax`. A function it does not allow is `UnknownFunction` where it is called, and anywhere else its name is a
name like any other: a syntax without `exp` reads `exp` as it reads `expo`.

Not in the language: comparisons and conditions, assignments, functions of one's own, units. An application chooses
which formula applies, binds the constants it uses and converts units before it binds values, so that a formula stays
one expression, read at a glance.

## 2. Errors

Reading stops at the first error, from left to right, and returns a `FormulaDiagnostic`: a `FormulaErrorCode` and the
span of the character, token or construct at fault, or an empty span at the end when the text ends too soon. Nothing
throws for text; only a `null` text is an `ArgumentNullException`. The codes are language-neutral, as the calculator's
error kinds are: the words are the application's.

| Code | Examples | Span |
|---|---|---|
| `Empty` | an empty text, white space | The whole text |
| `UnexpectedCharacter` | `a<b`, `a=b`, `a;b`, `$a`, `x²`, `.` | The character: `<` |
| `MissingOperand` | `a+`, `*b`, `()`, `max(a,)` | What stands where an operand should: `*`, `)`; empty at the end of `a+` |
| `MissingOperator` | `2a`, `2(a+b)`, `(a)(b)`, `a b`, `1e5x` | The first token of the second operand: `a` in `2a` |
| `InvalidNumber` | `1.`, `.5`, `1.2.3`, `1e`, `1e+`, `1e99999999999` | The number: `1.`; `.3` in `1.2.3` |
| `MissingClosingParenthesis` | `(a+b`, `sqrt(a` | Empty, at the end |
| `UnmatchedClosingParenthesis` | `a+b)` | The `)` |
| `MisplacedComma` | `0,5` | The `,` |
| `UnknownFunction` | `foo(x)`, `k(a+b)`, `Sqrt(x)` | The name |
| `FunctionNotCalled` | `sqrt`, `2*sqrt+1` | The name |
| `WrongArgumentCount` | `sqrt(a,b)`, `max(a)`, `table(T)` | The call, from its name to its `)` |
| `NameExpected` | `sum(L+1)`, `sum(2)`, `sum((L))`, `table(T,1)` | The argument |
| `TooDeep` | 257 nested parentheses, signs or powers; a chain of 257 operators | Where the tree passes the limit |

## 3. Printing

A tree is printed three ways, all from the one tree that is evaluated, so what is shown is what is calculated:

| | `FormulaPrinter.Print` | `FormulaPrinter.PrintMath` | `FormulaPrinter.Layout` |
|---|---|---|---|
| For | Storing, comparing, fingerprinting | People: a report, a cell, a tooltip | Drawing: fractions, raised powers, roots |
| `M / (b × h0^2)` | `M/(b*h0^2)` | `M / (b × h0²)` | A `FormulaFraction` of `M` over `b × h0²` |

### Canonical form

`Print` writes one text per tree: no spaces, `+ - * / ^` and `,`, the names as written (in form C), the author's
parentheses, and each number as its significand and power of ten - `007.50E+03` is `7.50e3`, and `0.50` keeps its two
decimals. The text reads back as the same tree, which a property test checks over generated formulas. Two texts that
differ only in spacing, in the spelling of an operator or in leading zeros therefore have the same canonical text, and
two that differ in a name, a digit or a parenthesis do not: the canonical text is what an application stores, compares
or hashes to tell an edited formula from a reformatted one.

**The canonical form is a stored format**, as Canonical Linear Syntax is: once an application keeps it, a change of how
a tree prints changes what was stored. Such a change is a decision-log entry ([ARCHITECTURE.md](ARCHITECTURE.md)), with
a plan for the text already stored.

### The notation of mathematics

`PrintMath` writes:

- `×` for a product, `/` for a quotient, `−` (U+2212) for a difference and a sign, with spaces around the operators;
- a power whose exponent is a whole number written without decimals or a power of ten, or the negation of one, as
  superscript digits: `h0²`, `x⁻¹`; any other exponent after `^`: `x^0.5`, `x^(1/3)`, `x^n`;
- `√(x)` for `sqrt(x)` and `|x|` for `abs(x)`, without doubling the author's parentheses: `sqrt((a+b))` is `√(a + b)`;
- `Σ L` for `sum(L)`, `T[k]` for `table(T, k)`, and the other functions by name: `max(a, b)`;
- `10⁶` for a number written `1e6`, and `2.5 × 10³` for `2.5e3`.

What the tree cannot know, an application says in a `FormulaNotation` of its own, by overriding:

- `Symbol(name)`: how a name reads - `gamma_f` as `γf`, `h0` as `h₀`;
- `Table(table, key)`: how a row of a table reads, `T[k]` by default;
- `Number(number)`: the digits of a written number without its power of ten - `1 000`, or a decimal comma;
- `ArgumentSeparator`: `, ` by default; `; ` where the comma is the decimal mark;
- `ValueOf`, `ValuesOf` and `RowOf`: the values to write in place of names.

A formula is printed with its values, as a calculation is shown to be checked, by `FormulaValueNotation` of the Engine:
the values of a `FormulaBindings`, in a number format of the calculator (`NumberFormat.Norm1`, `NumberFormat.Fix(2)`)
or written by a function of the name and the value, which knows the quantity a name stands for and so its unit and its
decimals. With `M` = 60, `b` = 0.22, `h0` = 0.36, `a` = −5, `L` = [0.1, 0.2, 0.3], `T[k]` = 1.2 and no `q`, in `Norm1`:

```text
M/(b*h0^2)       60 / (0.22 × 0.36²)
10-a             10 − (−5)              a negative value next to an operator is put in parentheses
a^2              (−5)²
sum(L)           (0.1 + 0.2 + 0.3)      an empty list prints 0
table(T,k)*q     1.2 × q                a name without a value keeps its symbol
```

Only names are replaced: a number written in the formula keeps its text, and `10` stays `10` in `Fix(2)`.

### Layout

`Layout` returns the words of `PrintMath` as boxes to draw: `FormulaRow` for pieces side by side, `FormulaAtom` for a
piece of text with its `FormulaAtomKind` - a symbol, a number, an operator, a function's name, a separator or a value -
so that a drawing sets a symbol in italics and a function name upright, `FormulaFraction`, `FormulaPower`,
`FormulaRoot`, and `FormulaFence` for brackets as tall as what they hold. A quotient is a fraction without its `/`,
except inside an exponent, where it stays on one line; the parentheses written around a whole numerator, denominator,
exponent, root or absolute value are dropped, being drawn already. The layout says what goes where; fonts, sizes and
lines are the drawing program's.

## 4. Evaluation

`FormulaEvaluator.Evaluate(formula, bindings)` calculates a tree with the values bound to its names (`FormulaBindings`)
and returns a `FormulaResult`: a `Value`, or a `FormulaError` with its kind, its span and, for a name or a row that is
missing, the name.

### 4.1 The precision rule

A formula is calculated by the arithmetic and the functions of the line (`ValueMath`, `Operations`), so it is as
precise as the calculator, and more precise than the same formula in `double`:

| Formula | Result | Why |
|---|---|---|
| `0.1+0.2` | 0.3, exactly | A written number is read into `decimal` (invariant I2) |
| `M/(b*h0^2)`, with 60, 0.22 and 0.36 | 2104.3771043771043771043771044 | `decimal` throughout, rounded at the 29th significant digit |
| `sqrt(2)` | 1.41421356237310 | A function on `double` gives 15 significant digits |
| `sqrt(2)*sqrt(2)` | 2, exactly | √2 carries its exact form (PRECISION.md §3) |
| `atan(1)*4` | 3.141592653589792 | 15 digits of atan(1), multiplied by 4 exactly |
| `cos(pi/2)`, with `pi` bound to `Value.Pi` | 0, exactly | π carries its exact form: π/2 is an exact right angle |
| `1e-20` | 1×10⁻²⁰, as `double` | Below 10⁻¹⁴, `decimal` would keep fewer than 15 digits |

- A written number is read as the line reads a literal (PRECISION.md §3): into `decimal` exactly; through `double`
  below 10⁻¹⁴ or beyond ±7.9×10²⁸; rounded by `decimal`, and no longer exact, beyond 28 significant digits.
- `+`, `-`, `*`, `/` and whole powers of `decimal` values are exact while the result fits. A quotient that does not
  terminate is rounded at its 28th or 29th significant digit and stays so: `1/3*3` is 0.9999999999999999999999999999,
  10⁻²⁸ from 1, where `double` is 1 by the luck of its own rounding, and any display rounds both to 1. A product or a
  quotient that lands below 10⁻¹⁴ is computed again from its operands in `double`.
- A root, a logarithm, an exponential, a trigonometric function and a power with an exponent that is not whole are
  computed on `double`, as `System.Math` computes them, and come back to `decimal` at 15 significant digits.
- A value bound as `decimal` is exact. A `double` is bound as `Value.FromDouble(x)`, which applies the rule where the
  application's code shows it: the `double` 0.1 is bound as the decimal 0.1, not as the binary fraction
  0.1000000000000000055511151231257827….
- `sum(L)` adds the list in order from an exact zero, so a sum of decimals is exact.
- `min` and `max` keep the first of equal values: 1.0 and 1.00 are equal, and the scale of a value is part of how it
  prints.
- A formula has no constants: the application binds them. `Value.Pi` and `Value.E` carry the exact forms of π and e,
  so with `pi` bound to `Value.Pi`, `sin(pi)` and `cos(pi/2)` are exactly 0 and `tan(pi/2)` is `OutOfDomain`, where π
  in `double` gives 1.2×10⁻¹⁶, 6.1×10⁻¹⁷ and 1.6×10¹⁶.

### 4.2 Range and work

- The range is that of `double`, ±1.8×10³⁰⁸ (the `Extended` profile, PRECISION.md §10), not the calculator's 10¹⁰⁰: a
  formula serves engineering and accounting work, not a 10-digit display. `exp(709)` is 8.2×10³⁰⁷; `exp(710)` is
  `OutOfRange`.
- The language has no loop. The work of an evaluation is bounded by the size of the tree, at most 256 levels deep, and
  by the lists bound to `sum`, as a statistics sum is by its rows; it needs no budget of its own.

### 4.3 Errors

Evaluation stops at the first error, operands from left to right: with nothing bound, `x/0 + y` reports `x`, and
`1/0 + y` the division. Nothing throws for a value; only a `null` formula or bindings is an `ArgumentNullException`.

| Kind | Examples | Span |
|---|---|---|
| `DivisionByZero` | `a/0`, `M/(h0-h0)`, `0^-1` | The operator |
| `OutOfDomain` | `sqrt(-1)`, `ln(0)`, `log(-1)`, `asin(2)`, `acos(-1.5)`, `tan(pi/2)`, `(-8)^0.5`, `(-8)^(1/3)` | The call; the `^` of a power |
| `OutOfRange` | `exp(710)`, `1e200*1e200`, `10^400`, `1e400` | The call, the operator, or the number |
| `UnboundName` | `x+1` with no number `x`; `sum(M)` with no list `M`; `table(T, k)` with no table `T` or no key `k` | The name, which is also `FormulaError.Name` |
| `MissingRow` | `table(T, k)` where the text bound to `k` names no row of `T` | The call; `FormulaError.Name` is the table |

Where the line reports a Math ERROR, a formula says which of the first three it is, from the operation and its
operands, because a calculation sheet tells a division by zero from the root of a negative number.

### 4.4 Two powers that differ from the line

1. **`x^0` is 1 for every `x`, `0^0` included**, as in IEEE 754, where `pow(0, 0)` is 1, in every programming language,
   and in the polynomials and series a formula writes: a coefficient `(x/x0)^n` is 1 when `n` is 0, whatever `x`. On
   the calculator, 0⁰ is a Math ERROR (manual p. 171).
2. **A negative number has a real power only for a whole exponent**: `(-2)^3` is −8 and `(-2)^-2` is 0.25, but
   `(-8)^(1/3)` is `OutOfDomain`, where the calculator takes the real cube root, −2. An exponent calculated from data is
   a fraction of odd denominator only by the accident of its last digit: 2/63.3 is 20/633, whose denominator is odd, so
   a real root would exist, and 2/63.2 is 5/158, whose denominator is even, so none would. A formula whose outcome turns
   on the last digit of an input is not one an engineer can check. The real odd root of a negative number is written
   out instead: `-(abs(x)^(1/3))`.

### 4.5 The trade-off: cancellation

The rule holds the result of every function on `double` to 15 significant digits. Where a formula subtracts two such
results that share most of their digits, the difference keeps only the digits they do not share, and fewer than
`double` would keep, since `double` carries about 16.

`sqrt(x^2+1)-x` at x = 10⁷: √(10¹⁴+1) is 10000000.00000005, held as 10000000.0000000, so the difference is 0. The true
value is 4.99999999999999875×10⁻⁸, and `double` gives 5.03×10⁻⁸. Written without the difference,
`1/(sqrt(x^2+1)+x)`, the same quantity is 0.00000005, correct to 15 digits.

This is the price of what the rule guarantees - decimal input exact, the 10 displayed digits right, no binary noise in
a sum of money - and the one numerical work pays in any precision, a few digits later in `double`: a formula that
subtracts nearly equal results of functions is written in a form that does not, as here.

## 5. Using formulas in an application

1. **Read once, calculate many times.** Read the formulas when the rules are loaded and keep the trees: they are
   immutable and can be shared by any number of threads. Bindings are filled for each calculation; they may be read by
   evaluations at once, not while they change.
2. **Check the names when the rules load.** `Numbers`, `Lists`, `Tables` and `Keys` against the inputs, constants and
   earlier results the rules define: a misspelt name then fails when the rules load, not halfway through a calculation.
3. **Allow only the functions the rules need**, with a `FormulaSyntax` of their own.
4. **Store and compare the canonical text** (`FormulaPrinter.Print`), as the fingerprint of a reviewed formula: a new
   spacing leaves it as it is, an edit does not.
5. **Bind decimals where the inputs are decimal** - dimensions, loads, money - and they stay exact. Bind a `double` as
   `Value.FromDouble(x)`.
6. **Read a result by its kind.** A result is held as `decimal` or as `double` (`Value.Kind`): `ToDecimal()` reads the
   first, `ToDouble()` either. Round only where the application shows or stores a value, with
   `Math.Round(decimal, int, MidpointRounding)` (PRECISION.md §5).
7. **Show the calculation** with `PrintMath(formula, new FormulaValueNotation(bindings, format, notation))`, the
   notation carrying the symbols and the decimal mark of the locale, or draw it with `Layout`.
8. **Report an error with its kind and span**: a `FormulaDiagnostic` when the text is read, a `FormulaError` when it is
   calculated; the application words it.
