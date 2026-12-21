# Formulas

The formulas of design codes, calculation sheets and accounting policies - `M / (b × h₀²)`, `max(ρ, ρ_min)`,
`γ_f × G + γ_q × Q` - are a language of their own. `FormulaParser` reads it, `FormulaPrinter` prints it and
`FormulaSheet` orders a chain of formulas that define names from one another (Barbatos.Pallas.Expressions);
`FormulaEvaluator` calculates a formula or a sheet with the values of its names, under the precision rule of
[PRECISION.md](PRECISION.md), step by step where a calculation sheet shows it in stages, and `FormulaDimensions` checks
its units (Barbatos.Pallas.Engine).

It is not Canonical Linear Syntax ([LINEAR-SYNTAX.md](LINEAR-SYNTAX.md)), the text of the keys typed on the
calculator: there, variables are single letters, `2a` is a product, and `6÷2(1+2)` is 1 because a multiplication with
its sign left out binds tighter than `÷`. A formula is read as the standard it comes from prints it. A reading that
differs from its author's is a wrong result that no reviewer sees in the number, so a formula has names of any length,
no implicit multiplication, the precedence of mathematics, and a text that is read one way or refused.

- [1. The language](#1-the-language)
- [2. Errors](#2-errors)
- [3. Printing](#3-printing)
- [4. Evaluation](#4-evaluation)
- [5. Dimensions](#5-dimensions)
- [6. Steps](#6-steps)
- [7. Sheets](#7-sheets)
- [8. Using formulas in an application](#8-using-formulas-in-an-application)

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
- `DrawnSymbol(name)`: how `Layout` draws it, in runs on the line and lowered as subscripts - `h0` as h with a
  subscript 0, `M_Ed` as M with a subscript Ed - where a standard sets part of a symbol lower;
- `Table(table, key)`: how a row of a table reads, `T[k]` by default;
- `Number(number)`: the digits of a written number without its power of ten - `1 000`, or a decimal comma;
- `ArgumentSeparator`: `, ` by default; `; ` where the comma is the decimal mark;
- `ValueOf`, `ValuesOf` and `RowOf`: the values to write in place of names;
- `ResultOf`: the value to write in place of a part already calculated (§6).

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
piece of text with its `FormulaAtomKind` - a symbol or its subscript, a number, an operator, a function's name, a
separator or a value - so that a drawing sets a symbol in italics and a function name upright, `FormulaFraction`,
`FormulaPower`, `FormulaRoot`, and `FormulaFence` for brackets as tall as what they hold. A quotient is a fraction
without its `/`, except inside an exponent, where it stays on one line; the parentheses written around a whole
numerator, denominator, exponent, root or absolute value are dropped, being drawn already. The layout says what goes
where; fonts, sizes and lines are the drawing program's.

A symbol is drawn in the runs its notation gives (`DrawnSymbol`): an atom of kind `Symbol` for each run on the line and
of kind `Subscript` for each run set lower and smaller, side by side in a row; with no runs it is one `Symbol` atom, the
text of `Symbol`. `PrintMath` writes `Symbol`, so a notation keeps the two alike.

**Every box has the part of the formula it draws** (`FormulaLayout.Node`): a name, a number and a value written in
place of a part have their own node, and an operation is a box of its node that holds the boxes of its operands - the
row of `a + b` with its `+`, the fraction, the power, the root, the name, parentheses and separators of a function. Rows
are merged, so in `a × b × c` the two products share one row, and a part is drawn by the boxes whose node lies within
its span (`SourceSpan.Contains`): `a × b` is the three boxes of its span. That is how a drawing finds the part under the
pointer, and marks the part an error is about (`FormulaError.Node`, `FormulaDimensionError.Node`) or a step calculates
(§6). Spans index into the text of one formula, so the boxes of each formula of a sheet are looked up in its own layout.

## 4. Evaluation

`FormulaEvaluator.Evaluate(formula, bindings)` calculates a tree with the values bound to its names (`FormulaBindings`)
and returns a `FormulaResult`: a `Value`, or a `FormulaError` with its kind, the part of the formula at fault
(`FormulaError.Node`), its span and, for a name or a row that is missing, the name.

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
- Once the written numbers of a tree have been read, the first time it is calculated, an evaluation allocates
  nothing, except where it looks for an exact form, as the line does: for the square root of an exact decimal
  (`sqrt(x)`, `x^0.5`), and in what is calculated from a value that has one, such as √2 or π. It takes from tens of
  nanoseconds for a name to about a microsecond for a dozen operations; the square root of an exact decimal takes about
  2 µs more, the search for its form (ARCHITECTURE.md §9). A formula is not compiled: what an evaluation costs is its
  arithmetic and the lookup of its names, which a compiled form would not save.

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
| `UncalculatedName` | `xi` in `As = xi*Rb*b*h0/Rs` when the formula of `xi`, in the same sheet, gave no value (§7) | The name, which is also `FormulaError.Name` |

The span is that of `FormulaError.Node`, except for an arithmetic operation, whose node is the operation and whose span
is its operator: the `/` of `a/0`, the `^` of `(-8)^0.5`.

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

## 5. Dimensions

`FormulaDimensions.Check` (Barbatos.Pallas.Engine) finds the dimension of a formula from the dimensions of its names,
and checks it against the dimension its unit says. A formula that adds a depth to an area gives a number for every
input, and a wrong one: no test of values finds it unless the expected value was worked out another way. The check
needs no values, so an application runs it over every formula it has when it loads them.

### 5.1 Dimensions and units

A dimension (`QuantityDimension`) is the powers of the seven base quantities of the SI - length L, mass M, time T,
electric current I, temperature Θ, amount of substance N and luminous intensity J - and prints as ISO 80000-1 writes
it: `L²·M·T⁻²` for a moment, `1` for a pure number. An exponent is a fraction, since a root halves it: `sqrt(A)` of an
area is L, `H^(3/4)` is L^(3/4). It is held as a whole number of 720720ths, the least common multiple of 1 to 16, so
every fraction of denominator up to 16 is exact without a type of rational numbers.

`UnitDimensions.SI` reads a unit as standards write it: symbols of the SI with every prefix, the units accepted for use
with it, bar, % and ‰, joined by `·`, `⋅`, `*`, `.` or a space, each with a power in superscript or after a caret
(`m²`, `s⁻¹`, `m^(3/4)`), then at most one solidus and one symbol or a product in parentheses, `W/(m·K)`. `W/m·K` and
`W/m/K` are refused rather than read one of the two ways they can be. An application adds the symbols of its own
practice with `With`, read whole and before those of the SI: `T` for the tonne-force where the SI reads the tesla, `g`
for an acceleration in multiples of g_n where the SI reads the gram - `kg` stays the kilogram, since a prefix is read
only before a symbol of the SI. Only the dimension is read: kN and N, mm and m are alike, because a formula writes its
conversions as numbers (`/ 1e6`) that no check can tell from a coefficient.

### 5.2 The rules

| Part of a formula | Its dimension | Error, and its span |
|---|---|---|
| A written number | A pure number, but see §5.3 | |
| A name | What the application gives; for `sum(L)` and `table(T, k)`, that of the list and of the table - a key, which picks a row, has none | `UnknownDimension`, the name |
| `a + b`, `a - b`, `min`, `max` | That of the operands, which must be alike | `Unlike`, the operand that differs from those before it |
| `a * b`, `a / b` | The exponents added, or subtracted | |
| `-a`, `(a)`, `abs`, `floor`, `ceil` | That of `a` | |
| `sqrt(a)` | Half that of `a` | |
| `a ^ b` | `b` is a pure number; if `a` has a dimension, `b` is written in numbers alone, and is evaluated and read as a fraction of denominator 16 or less | `NotDimensionless`, `VariableExponent` or `IrregularExponent`, the exponent |
| `exp`, `ln`, `log` and the trigonometric functions | A pure number, of a pure number | `NotDimensionless`, the argument |
| The whole formula, given the dimension expected of it | That dimension | `Mismatch`, the formula |

The check stops at the first error, operands from left to right, as evaluation does. An error carries the dimension
found and the one expected, so an application can say "L² where L was expected", and the part at fault
(`FormulaDimensionError.Node`), whose span is the error's but for a product, whose span is its operator. A sheet is
checked formula by formula in its order (§7).

### 5.3 Numbers that carry a unit

Codes write quantities in numbers: `h - 30` takes a cover of 30 mm from a depth in mm, `max(0, N)` compares a force
with none, `max(e1, e2, 10)` ends with 10 mm. A check that took every written number for a pure number would flag them
all. So a part written in numbers alone, with no name, is in the unit of what it is added to, subtracted from or
compared with, and a formula written in numbers alone has the dimension expected of it: a cover of `25` is 25 mm. In a
product, a number is a coefficient: a pure number.

What this cannot see is a number in the wrong scale - a 30 meant in millimetres where the depth is in metres - which no
dimension shows, any more than kN against N. What it does show is a number that stands for a quantity in a product: the
second moment of area of a strip 1000 mm wide, written `1000 * t^3 / 12`, is L³ where mm⁴ says L⁴; and an empirical
formula whose coefficient carries a unit, Manning's `R^(2/3) * sqrt(S) / n` for a velocity, is L^(2/3) until `n` is
given its unit, s·m^(-1/3). A name for the width and a unit for the coefficient are what the check asks for, and they
tell the next reader of the formula what the number meant.

## 6. Steps

A calculation sheet does not jump from a long formula to its result: it shows the formula, its values, and the stages
between, so that a checker follows it with a pocket calculator.

```text
ξ = 1 − √(1 − 2αm) = 1 − √(1 − 2 × 0.183) = 1 − √(1 − 0.366) = 1 − √(0.634) = 1 − 0.796 = 0.204
```

`FormulaEvaluator.Trace` calculates a formula as `Evaluate` does, operation for operation, and keeps the value of each
operation (`FormulaTrace.Steps`, each a `FormulaStep`). A step is an arithmetic operation, a function - `sum` included -
or the sign of something calculated; a number, a name, a row of a table and the sign of one of them, `−5`, are written
as values already and are not steps. When the calculation fails, the steps before the error are kept.

Each step has a **stage**, the innermost first: 1 for an operation on values alone, and one more than the latest stage of
its operands otherwise; a sign takes the stage of what it signs. Stage *k* of the sheet is the formula with every step
of stage *k* or less written as its value, by `FormulaStepNotation` over the notation of the values:

| Stage | `Rb*b*x*(h0 - 0.5*x) + Rsc*As*(h0 - a)` |
|---|---|
| 0, the values | `11.5 × 220 × 75 × (360 − 0.5 × 75) + 280 × 226 × (360 − 40)` |
| 1 | `2530 × 75 × (360 − 37.5) + 63280 × 320` |
| 2 | `189750 × 322.5 + 20249600` |
| 3 | `61194375 + 20249600` |
| 4, the result | `81443975` |

A sheet seldom prints every stage: the stage before the result, here the two terms, is the one a checker reads most
often, and an application chooses. A step is written in the format it is given, a `NumberFormat` or a function of the
step, and replaces the whole part it calculates, the author's parentheses included: `(a + b) × c` becomes `5 × c`, and a
negative value is put in parentheses next to an operator, `75 × (−40.22)`.

**A step is held as calculated, and only its text is rounded.** The next stage is calculated from the value, not from
its text, so `1 − 0.796` is 0.203758830504225, from √0.634 = 0.796241169495775: a checker who recalculates from the
rounded text may differ in the last digit shown, as on any calculation sheet, and the result is the one `Evaluate` gives.

## 7. Sheets

A calculation sheet is a chain of formulas, each defining a name the formulas after it use:

```text
αm = M / (Rb × b × h0²)
ξ  = 1 − √(1 − 2αm)
As = ξ × Rb × b × h0 / Rs
```

`FormulaSheet.Create` (Barbatos.Pallas.Expressions) takes each name with the formula that defines it, in the order the
sheet is written in, and finds once what an application would otherwise work out again at every edit:

- **the order to calculate them in** (`Names`): the order given wherever it calculates, and a formula needed earlier
  moved to just before the first that needs it, so a sheet written in order is calculated, and printed, as written;
- **its inputs**, the names the formulas use and none defines, by the role they are used in (`Inputs`, `Lists`,
  `Tables`, `Keys`): what a calculation binds, and what an application checks against its data when the rules load;
- **what each formula uses, and what uses each name** (`Uses`, `UsedBy`): the formulas a change reaches first.

A name is compared after normalization to form C, as a formula reads it. A sheet that cannot be calculated is a
`FormulaSheetError` instead, the first found of these kinds, in this order:

| Kind | Example | `Name` | `Node` |
|---|---|---|---|
| `DuplicateName` | `a` defined twice | The name | Its second formula |
| `NotANumber` | `sum(q)`, where a formula defines the number `q` | The name whose formula misuses `q` | The `q` misused |
| `Cycle` | `a = b + 1` and `b = 2*a` | The name whose formula closes the cycle | The use that closes it; `Cycle` lists the names, each using the next and the last the first |

The node is in the formula of `Name`, and its span in that formula's text. The search keeps its path on a list rather
than on the stack of calls, so a chain of any length is ordered, and a cycle of any length found.

`FormulaEvaluator.Calculate(sheet, inputs)` (Barbatos.Pallas.Engine) calculates each formula in that order, as
`Evaluate` does, with the inputs and the values of the formulas before it, and returns a `FormulaSheetCalculation`:

1. **A chain is as precise as one formula.** A value passes from one formula to the next as the engine holds it, never
   printed, rounded or turned into a `double` on the way: `As` above is, to the last digit, the one formula
   `(1 - sqrt(1 - 2*(M/(Rb*b*h0^2))))*Rb*b*h0/Rs`.
2. **A formula that fails is its own result, and fails only the formulas that need it.** A formula that uses the name
   of one that failed is `UncalculatedName` at that use; the others are calculated, so one rule out of its domain
   leaves the rest of the sheet to check.
3. **A name the sheet defines is never an input**: one bound in the inputs is not read.
4. **Only the formulas that apply**, with `Calculate(sheet, inputs, names)`: the names asked for and those they need,
   in the order of the sheet. A sheet may hold a formula for each case a standard distinguishes, of which an application
   calculates the one that applies; the others need inputs it does not have.

`Recalculate(inputs)` calculates the same names with new inputs, all of them as for a first calculation, and `Changed`
names the values that differ from the calculation before: the inputs the formulas use, then the names, in the order of
the sheet; on a first calculation, all of them. A view draws again what it names - a formula printed with its values
when its name or one it uses is among them. Values are compared as the engine holds them, more strictly than
`Value.Equals`: 1.0 and 1.00 differ, since they print apart, and so do two equal numbers of which one carries an exact
form that later operations calculate through - the sine of `Value.Pi` is 0, and that of `Value.FromDouble(double.Pi)`
is not. Every formula is calculated again: a sheet of three takes about 10 µs and one of a hundred about 0.13 ms
(ARCHITECTURE.md §9), so a calculation that skipped what a change does not reach would save less than a frame, and
would add a way to be wrong.

`ToBindings()` returns the inputs and the value of each formula bound to its name, which print a formula of the sheet
with the values it was calculated with (`FormulaValueNotation`, §3) and trace it in stages (`FormulaEvaluator.Trace`,
§6). A calculation is immutable and may be recalculated on many threads at once. It keeps a copy of the inputs it was
given, so an application may edit one set of bindings as the user types and recalculate with it.

`FormulaDimensions.Check(sheet, dimensionOf)` checks the formulas in the same order (§5). A name with a dimension given
has it, its formula must have it, and the formulas after it use it whether its formula has it or not, so a mismatch is
reported once; a name with none given takes the dimension its formula has. A sheet needs the units of its inputs and of
its results, not of every name between.

## 8. Using formulas in an application

1. **Read once, calculate many times.** Read the formulas when the rules are loaded and keep the trees: they are
   immutable and can be shared by any number of threads, and the values of their written numbers are read once and
   kept with them. Bindings are filled for each calculation; they may be read by
   evaluations at once, not while they change.
2. **Check the names when the rules load.** `Numbers`, `Lists`, `Tables` and `Keys` against the inputs, constants and
   earlier results the rules define, or the inputs of a sheet (§7), which also finds a name defined twice and one that
   needs its own value: a misspelt name then fails when the rules load, not halfway through a calculation.
3. **Check the dimensions when the rules load**, where the rules keep a unit beside each name and formula:
   `FormulaDimensions.Check(formula, dimensionOf, expected)`, or `FormulaDimensions.Check(sheet, dimensionOf)`, with
   `dimensionOf` reading the unit of a name through `UnitDimensions` (§5).
4. **Calculate a chain of formulas as a sheet** (§7): `FormulaEvaluator.Calculate` when the inputs are first known,
   `Recalculate` when they change, and draw again what `Changed` names.
5. **Allow only the functions the rules need**, with a `FormulaSyntax` of their own.
6. **Store and compare the canonical text** (`FormulaPrinter.Print`), as the fingerprint of a reviewed formula: a new
   spacing leaves it as it is, an edit does not.
7. **Bind decimals where the inputs are decimal** - dimensions, loads, money - and they stay exact. Bind a `double` as
   `Value.FromDouble(x)`.
8. **Read a result by its kind.** A result is held as `decimal` or as `double` (`Value.Kind`): `ToDecimal()` reads the
   first, `ToDouble()` either. Round only where the application shows or stores a value, with
   `Math.Round(decimal, int, MidpointRounding)` (PRECISION.md §5).
9. **Show the calculation** with `PrintMath(formula, new FormulaValueNotation(bindings, format, notation))`, the
   notation carrying the symbols and the decimal mark of the locale, or draw it with `Layout`, each symbol in the runs
   of `DrawnSymbol` and each box with the part it draws (§3); and a long formula in stages, with
   `FormulaEvaluator.Trace` and `FormulaStepNotation` (§6). The bindings of a formula of a sheet are those of its
   calculation, `ToBindings()`.
10. **Report an error with its kind and span**: a `FormulaDiagnostic` when the text is read, a `FormulaSheetError` when
    a sheet is made, a `FormulaDimensionError` when a dimension is checked, a `FormulaError` when a formula is
    calculated; the last three with the part at fault, whose boxes the layout marks. The application words it.
