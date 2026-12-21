# Barbatos Pallas

**A scientific calculator that calculates in decimal: 0.1 + 0.2 = 0.3, exactly.**

In binary floating point (the `double` most software uses), 0.1 + 0.2 comes out as
0.30000000000000004. Barbatos Pallas does its arithmetic in .NET's `decimal`, so 0.1 + 0.2 is
exactly 0.3. Where a built-in number type would quietly drop digits, Pallas detects it.

- **Results keep their exact form** where they have one: fractions, surds, multiples of π. For
  example, 2/3 + 1 1/2 gives 13/6, and 10√2 + 15×3√3 gives 45√3 + 10√2.
- **sin, ln, √ and the other transcendental functions** are correct to about 15 significant digits,
  measured against 40-digit references.
- **Functionally matched to a reference scientific calculator**, by a test suite built from the
  worked examples in that calculator's own manual.

## Thirteen applications

Calculate, Complex, Base-N, Matrix, Vector, Statistics, Distribution, Equation, Inequality, Ratio,
Spreadsheet, Table (with its graph) and Math Box.

- Each application has its own keypad, with the CATALOG, FORMAT, STO and RCL menus.
- Derivatives, integrals, and checking equalities and inequalities.
- A long calculation runs in the background, so the window never freezes. Press AC to stop it.
- Your session, history, window position and language are kept for next time.

## Open source

All of the source, the app and the calculation engine alike, is under the MIT licence:
[github.com/Barbatos-Labs/Barbatos.Pallas](https://github.com/Barbatos-Labs/Barbatos.Pallas).

.NET developers can use the same engine through two NuGet packages, `Barbatos.Pallas.Engine` and
`Barbatos.Pallas.DependencyInjection`, for .NET 8, 9 and 10.

## Nothing is sent anywhere

The app does not use the network and needs no account. Everything stays on your machine. If the app
meets an error, it writes a crash report on your machine and tells you where. The report is not sent
anywhere.

## Requirements

Windows 64-bit (x64). No .NET to install: the installer carries it.

The app is in English and Vietnamese.
