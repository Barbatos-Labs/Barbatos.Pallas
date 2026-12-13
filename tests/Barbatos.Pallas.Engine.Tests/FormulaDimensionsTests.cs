// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Immutable;
using Barbatos.Pallas.Expressions;
using Barbatos.Pallas.Expressions.Tests.Support;
using CsCheck;

namespace Barbatos.Pallas.Engine.Tests;

/// <summary>
/// The dimension of a formula (docs/FORMULAS.md §5): the algebra of dimensions and how they print, the units the SI and an
/// application write, every rule of the check with its error and span, and the check over generated formulas.
/// </summary>
public sealed class FormulaDimensionsTests
{
    private static readonly QuantityDimension Force = QuantityDimension.Mass * QuantityDimension.Length / QuantityDimension.Time.Pow(2);

    // The units of the names the formulas below use; L is a list, Cover a table, and exposure the key of a row.
    private static readonly Dictionary<string, string> Units = new(StringComparer.Ordinal)
    {
        ["h"] = "mm",
        ["h0"] = "mm",
        ["b"] = "mm",
        ["c"] = "mm",
        ["H"] = "m",
        ["A_s"] = "mm²",
        ["N"] = "kN",
        ["M"] = "kN·m",
        ["q"] = "kN/m",
        ["R_b"] = "MPa",
        ["k"] = "-",
        ["n"] = "-",
        ["gamma"] = "-",
        ["t"] = "s",
        ["L"] = "kN",
        ["Cover"] = "mm",
    };

    public static TheoryData<string, string> Units_AndTheirDimensions => new()
    {
        { "m", "L" },
        { "mm", "L" },
        { "km", "L" },
        { "dm", "L" },
        { "dam", "L" },
        { "µm", "L" },
        { "μm", "L" },
        { "kN", "L·M·T⁻²" },
        { "daN", "L·M·T⁻²" },
        { "MPa", "L⁻¹·M·T⁻²" },
        { "GPa", "L⁻¹·M·T⁻²" },
        { "kN/m²", "L⁻¹·M·T⁻²" },
        { "daN/m²", "L⁻¹·M·T⁻²" },
        { "kN/m", "M·T⁻²" },
        { "kN/m³", "L⁻²·M·T⁻²" },
        { "mm²", "L²" },
        { "mm⁴", "L⁴" },
        { "m³", "L³" },
        { "mm²/m", "L" },
        { "kN·m", "L²·M·T⁻²" },
        { "kN⋅m", "L²·M·T⁻²" },
        { "kN*m", "L²·M·T⁻²" },
        { "kN.m", "L²·M·T⁻²" },
        { "kN m", "L²·M·T⁻²" },
        { "kN · m", "L²·M·T⁻²" },
        { "kN·m/m", "L·M·T⁻²" },
        { "kN·m/rad", "L²·M·T⁻²" },
        { "N·mm²", "L³·M·T⁻²" },
        { " kN / m² ", "L⁻¹·M·T⁻²" },
        { "s", "T" },
        { "min", "T" },
        { "h", "T" },
        { "d", "T" },
        { "ms", "T" },
        { "1/s", "T⁻¹" },
        { "1 / (s·m)", "L⁻¹·T⁻¹" },
        { "s⁻¹", "T⁻¹" },
        { "s^-1", "T⁻¹" },
        { "s^−1", "T⁻¹" },
        { "s^(-1)", "T⁻¹" },
        { "m^2", "L²" },
        { "m^+2", "L²" },
        { "m^0", "1" },
        { "m⁰", "1" },
        { "m^(3/4)", "L^(3/4)" },
        { "m^(2/4)", "L^(1/2)" },
        { "s·m^(-3/4)", "L^(-3/4)·T" },
        { "m¹²", "L¹²" },
        { "s⁻¹²", "T⁻¹²" },
        { "-", "1" },
        { "1", "1" },
        { "%", "1" },
        { "‰", "1" },
        { "°", "1" },
        { "′", "1" },
        { "″", "1" },
        { "rad", "1" },
        { "mrad", "1" },
        { "sr", "1" },
        { "g", "M" },
        { "kg", "M" },
        { "t", "M" },
        { "kt", "M" },
        { "Da", "M" },
        { "A", "I" },
        { "mA", "I" },
        { "K", "Θ" },
        { "°C", "Θ" },
        { "mol", "N" },
        { "mol/L", "L⁻³·N" },
        { "cd", "J" },
        { "lm", "J" },
        { "lx", "L⁻²·J" },
        { "Hz", "T⁻¹" },
        { "kHz", "T⁻¹" },
        { "Bq", "T⁻¹" },
        { "Pa", "L⁻¹·M·T⁻²" },
        { "bar", "L⁻¹·M·T⁻²" },
        { "mbar", "L⁻¹·M·T⁻²" },
        { "J", "L²·M·T⁻²" },
        { "eV", "L²·M·T⁻²" },
        { "kW·h", "L²·M·T⁻²" },
        { "W", "L²·M·T⁻³" },
        { "C", "T·I" },
        { "V", "L²·M·T⁻³·I⁻¹" },
        { "F", "L⁻²·M⁻¹·T⁴·I²" },
        { "Ω", "L²·M·T⁻³·I⁻²" },
        { "Ω", "L²·M·T⁻³·I⁻²" },
        { "S", "L⁻²·M⁻¹·T³·I²" },
        { "Wb", "L²·M·T⁻²·I⁻¹" },
        { "T", "M·T⁻²·I⁻¹" },
        { "H", "L²·M·T⁻²·I⁻²" },
        { "Gy", "L²·T⁻²" },
        { "Sv", "L²·T⁻²" },
        { "kat", "T⁻¹·N" },
        { "ha", "L²" },
        { "L", "L³" },
        { "l", "L³" },
        { "mL", "L³" },
        { "J/(kg·K)", "L²·T⁻²·Θ⁻¹" },
        { "W/(m·K)", "L·M·T⁻³·Θ⁻¹" },
        { "W/( m · K )", "L·M·T⁻³·Θ⁻¹" },
    };

    public static TheoryData<string, string> Formulas_AndTheirDimensions => new()
    {
        { "h", "L" },
        { "b*h0^2", "L³" },
        { "M/(b*h0^2)", "L⁻¹·M·T⁻²" },
        { "N/(b*h)", "L⁻¹·M·T⁻²" },
        { "A_s/(b*h0)", "1" },
        { "q*h^2/8", "L²·M·T⁻²" },
        { "sqrt(A_s)", "L" },
        { "H^(3/4)", "L^(3/4)" },
        { "h^0.5", "L^(1/2)" },
        { "h^(1/3)", "L^(1/3)" },
        { "h^(2/3)", "L^(2/3)" },
        { "h^(1/16)", "L^(1/16)" },
        { "h^(0.25+0.5)", "L^(3/4)" },
        { "h^(4/2)", "L²" },
        { "h^sqrt(4)", "L²" },
        { "h^-1", "L⁻¹" },
        { "h^0", "1" },
        { "(h/h0)^n", "1" },
        { "k^n", "1" },
        { "2^n", "1" },
        { "-h", "L" },
        { "(h)", "L" },
        { "abs(N)", "L·M·T⁻²" },
        { "floor(h)", "L" },
        { "ceil(h)", "L" },
        { "min(h, b)", "L" },
        { "max(0, N)", "L·M·T⁻²" },
        { "max(0, 1)", "1" },
        { "h - 30", "L" },
        { "30 - h", "L" },
        { "h + 2*3", "L" },
        { "max(H/500, c/20, 15)", "L" },
        { "min(3*t, 1.5)", "T" },
        { "sum(L)", "L·M·T⁻²" },
        { "sum(L)/b", "M·T⁻²" },
        { "table(Cover, exposure)", "L" },
        { "h - table(Cover, exposure)", "L" },
        { "exp(k)", "1" },
        { "ln(h/h0)", "1" },
        { "sin(gamma)", "1" },
        { "R_b*b*h0*(1 - k/2)", "L·M·T⁻²" },
        { "2*3", "1" },
        { "1e6", "1" },
    };

    public static TheoryData<string, FormulaDimensionErrorKind, int, int, string, string, string?> Errors => new()
    {
        { "h + A_s", FormulaDimensionErrorKind.Unlike, 4, 3, "mm²", "mm", null },
        { "h - N", FormulaDimensionErrorKind.Unlike, 4, 1, "kN", "mm", null },
        { "h + 1 + A_s", FormulaDimensionErrorKind.Unlike, 8, 3, "mm²", "mm", null },
        { "k + h", FormulaDimensionErrorKind.Unlike, 4, 1, "mm", "-", null },
        { "min(h, A_s)", FormulaDimensionErrorKind.Unlike, 7, 3, "mm²", "mm", null },
        { "max(0, h, N)", FormulaDimensionErrorKind.Unlike, 10, 1, "kN", "mm", null },
        { "2^h", FormulaDimensionErrorKind.NotDimensionless, 2, 1, "mm", "-", null },
        { "k^h", FormulaDimensionErrorKind.NotDimensionless, 2, 1, "mm", "-", null },
        { "exp(h)", FormulaDimensionErrorKind.NotDimensionless, 4, 1, "mm", "-", null },
        { "ln(h)", FormulaDimensionErrorKind.NotDimensionless, 3, 1, "mm", "-", null },
        { "log(h)", FormulaDimensionErrorKind.NotDimensionless, 4, 1, "mm", "-", null },
        { "sin(h)", FormulaDimensionErrorKind.NotDimensionless, 4, 1, "mm", "-", null },
        { "atan(N)", FormulaDimensionErrorKind.NotDimensionless, 5, 1, "kN", "-", null },
        { "h^n", FormulaDimensionErrorKind.VariableExponent, 2, 1, "mm", "-", null },
        { "h^(n)", FormulaDimensionErrorKind.VariableExponent, 2, 3, "mm", "-", null },
        { "h^(2*n)", FormulaDimensionErrorKind.VariableExponent, 2, 5, "mm", "-", null },
        { "h^0.123", FormulaDimensionErrorKind.IrregularExponent, 2, 5, "mm", "-", null },
        { "h^(1/17)", FormulaDimensionErrorKind.IrregularExponent, 2, 6, "mm", "-", null },
        { "h^(1/0)", FormulaDimensionErrorKind.IrregularExponent, 2, 5, "mm", "-", null },
        { "h^1e-20", FormulaDimensionErrorKind.IrregularExponent, 2, 5, "mm", "-", null },
        { "sqrt(h^(1/16))", FormulaDimensionErrorKind.IrregularExponent, 5, 8, "m^(1/16)", "-", null },
        { "x + h", FormulaDimensionErrorKind.UnknownDimension, 0, 1, "-", "-", "x" },
        { "h + x", FormulaDimensionErrorKind.UnknownDimension, 4, 1, "-", "-", "x" },
        { "sum(Q)", FormulaDimensionErrorKind.UnknownDimension, 4, 1, "-", "-", "Q" },
        { "table(Steel, exposure)", FormulaDimensionErrorKind.UnknownDimension, 6, 5, "-", "-", "Steel" },
        { "x + h + A_s", FormulaDimensionErrorKind.UnknownDimension, 0, 1, "-", "-", "x" },
        { "h + A_s + x", FormulaDimensionErrorKind.Unlike, 4, 3, "mm²", "mm", null },
        { "min(h, A_s, x)", FormulaDimensionErrorKind.UnknownDimension, 12, 1, "-", "-", "x" },
    };

    [Fact]
    public void TheBaseDimensions_PrintAsIso80000Writes()
    {
        QuantityDimension.Length.ToString().Should().Be("L");
        QuantityDimension.Mass.ToString().Should().Be("M");
        QuantityDimension.Time.ToString().Should().Be("T");
        QuantityDimension.ElectricCurrent.ToString().Should().Be("I");
        QuantityDimension.Temperature.ToString().Should().Be("Θ");
        QuantityDimension.AmountOfSubstance.ToString().Should().Be("N");
        QuantityDimension.LuminousIntensity.ToString().Should().Be("J");
        QuantityDimension.None.ToString().Should().Be("1");
        default(QuantityDimension).Should().Be(QuantityDimension.None);
    }

    [Fact]
    public void Dimensions_MultiplyDivideAndRaise_ByTheirExponents()
    {
        QuantityDimension length = QuantityDimension.Length;
        QuantityDimension moment = Force * length;

        (length * length).Should().Be(length.Pow(2));
        length.Multiply(length).Should().Be(length.Pow(2));
        (moment / length).Should().Be(Force);
        moment.Divide(length).Should().Be(Force);
        (QuantityDimension.Time * length).Should().Be(length * QuantityDimension.Time);
        moment.ToString().Should().Be("L²·M·T⁻²");
        length.Pow(-1).ToString().Should().Be("L⁻¹");
        length.Pow(10).ToString().Should().Be("L¹⁰");
        QuantityDimension.Time.Pow(-12).ToString().Should().Be("T⁻¹²");
        length.Pow(0).Should().Be(QuantityDimension.None);
        (length / length).IsNone.Should().BeTrue();
        QuantityDimension.None.IsNone.Should().BeTrue();
        length.IsNone.Should().BeFalse();
        (length / length).GetHashCode().Should().Be(QuantityDimension.None.GetHashCode());
    }

    [Fact]
    public void AnExponentBeyondTheRangeADimensionHolds_Overflows()
    {
        QuantityDimension huge = QuantityDimension.Length.Pow(int.MaxValue).Pow(5000);

        ((Action)(() => huge.Pow(2))).Should().Throw<OverflowException>();
        ((Action)(() => _ = huge * huge)).Should().Throw<OverflowException>();
        ((Action)(() => _ = huge / huge.Pow(-1))).Should().Throw<OverflowException>();
        ((Action)(() => _ = huge.Pow(-1) * huge.Pow(-1))).Should().Throw<OverflowException>();
        (huge / huge).Should().Be(QuantityDimension.None);
    }

    [Theory]
    [MemberData(nameof(Units_AndTheirDimensions))]
    public void TheSI_ReadsAUnit_AsStandardsWriteIt(string unit, string expected)
    {
        UnitDimensions.SI.TryParse(unit, out QuantityDimension dimension).Should().BeTrue(unit + " reads");

        dimension.ToString().Should().Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("xyz")]
    [InlineData("m2")]
    [InlineData("kgf")]
    [InlineData("k")]
    [InlineData("da")]
    [InlineData("m°C")]
    [InlineData("kmin")]
    [InlineData("kh")]
    [InlineData("k%")]
    [InlineData("W/m·K")]
    [InlineData("W/m/K")]
    [InlineData("W/m K")]
    [InlineData("W/(m·K")]
    [InlineData("W/()")]
    [InlineData("W/")]
    [InlineData("/m")]
    [InlineData("1·m")]
    [InlineData("1 m")]
    [InlineData("10/s")]
    [InlineData("m·")]
    [InlineData("·m")]
    [InlineData("m··m")]
    [InlineData("m ^2")]
    [InlineData("m^")]
    [InlineData("m^-")]
    [InlineData("m^1.5")]
    [InlineData("m^(1.5)")]
    [InlineData("m^(3/4")]
    [InlineData("m^3/4")]
    [InlineData("m^(1/0)")]
    [InlineData("m^(1/-2)")]
    [InlineData("m^(1/17)")]
    [InlineData("m⁻")]
    [InlineData("m^99999999999999")]
    [InlineData("m^99999999999999999999")]
    [InlineData("m⁹⁹⁹⁹⁹⁹⁹⁹⁹⁹⁹⁹⁹⁹⁹⁹⁹⁹⁹⁹")]
    [InlineData("m^9999999999999·m^9999999999999")]
    [InlineData("m^9999999999999/m^-9999999999999")]
    public void TheSI_DoesNotReadAUnitItDoesNotKnow_OrOneWrittenTwoWays(string unit)
    {
        UnitDimensions.SI.TryParse(unit, out QuantityDimension dimension).Should().BeFalse(unit + " does not read");

        dimension.Should().Be(QuantityDimension.None);
    }

    [Fact]
    public void AnApplicationsSymbol_IsReadWholeAndBeforeTheSI_AndTakesNoPrefix()
    {
        UnitDimensions units = UnitDimensions.SI.With("T", "kN").With("g", QuantityDimension.None).With("kgf", "N");

        Read(units, "T/m²").Should().Be(Force / QuantityDimension.Length.Pow(2), "T is the tonne-force");
        Read(units, "kgf/cm²").Should().Be(Force / QuantityDimension.Length.Pow(2));
        Read(units, "g").Should().Be(QuantityDimension.None, "g counts multiples of the standard acceleration");
        Read(units, "kg").Should().Be(QuantityDimension.Mass, "a prefix is read only before a symbol of the SI");
        Read(units, "mg").Should().Be(QuantityDimension.Mass);
        units.TryParse("kkgf", out _).Should().BeFalse("an application's symbol takes no prefix");
        Read(UnitDimensions.SI, "T").Should().Be(Read(UnitDimensions.SI, "Wb/m²"), "the SI's own units are left as they are");
        Read(UnitDimensions.SI.With("x", QuantityDimension.Length).With("x", QuantityDimension.Time), "x").Should().Be(QuantityDimension.Time);
        Read(UnitDimensions.SI.With("Ωx", QuantityDimension.Time), "Ωx").Should().Be(QuantityDimension.Time, "symbols are compared after normalization form C");
    }

    [Theory]
    [InlineData("")]
    [InlineData("-")]
    [InlineData("m2")]
    [InlineData("k N")]
    [InlineData("m/s")]
    [InlineData("m^")]
    [InlineData("m²")]
    [InlineData("m⁻")]
    [InlineData("m·")]
    [InlineData("m.")]
    [InlineData("m*")]
    [InlineData("(m)")]
    public void ASymbolThatCannotBeRead_IsRefused(string symbol)
    {
        ((Action)(() => UnitDimensions.SI.With(symbol, QuantityDimension.Length))).Should().Throw<ArgumentException>().WithParameterName(nameof(symbol));
        ((Action)(() => UnitDimensions.SI.With(symbol, "m"))).Should().Throw<ArgumentException>().WithParameterName(nameof(symbol));
    }

    [Fact]
    public void NullsAndAUnitThatCannotBeRead_AreRefused()
    {
        ((Action)(() => UnitDimensions.SI.With(null!, QuantityDimension.Length))).Should().Throw<ArgumentNullException>().WithParameterName("symbol");
        ((Action)(() => UnitDimensions.SI.With(null!, "m"))).Should().Throw<ArgumentNullException>().WithParameterName("symbol");
        ((Action)(() => UnitDimensions.SI.With("x", (string)null!))).Should().Throw<ArgumentNullException>().WithParameterName("unit");
        ((Action)(() => UnitDimensions.SI.With("x", "kgf"))).Should().Throw<ArgumentException>().WithParameterName("unit");
        ((Action)(() => _ = UnitDimensions.SI.TryParse(null!, out _))).Should().Throw<ArgumentNullException>().WithParameterName("unit");
    }

    [Theory]
    [MemberData(nameof(Formulas_AndTheirDimensions))]
    public void AFormula_HasTheDimensionOfItsNames(string text, string expected)
    {
        FormulaDimensionResult result = FormulaDimensions.Check(Parse(text), DimensionOf);

        result.Error.Should().BeNull();
        result.Succeeded.Should().BeTrue();
        result.Dimension.ToString().Should().Be(expected);
    }

    [Theory]
    [MemberData(nameof(Errors))]
    public void AnError_HasItsKind_TheSpanOfWhatDiffers_AndTheDimensionsFound(string text, FormulaDimensionErrorKind kind, int start, int length, string found, string expected, string? name)
    {
        FormulaNode formula = Parse(text);
        FormulaDimensionResult result = FormulaDimensions.Check(formula, DimensionOf);

        result.Succeeded.Should().BeFalse();
        result.Dimension.Should().Be(QuantityDimension.None);
        FormulaDimensionError error = result.Error!.Value;
        (error with { Node = formula }).Should().Be(new FormulaDimensionError(kind, formula, new SourceSpan(start, length), Read(UnitDimensions.SI, found), Read(UnitDimensions.SI, expected), name));
        FormulaTree.Nodes(formula).Should().Contain(error.Node, "the node is the part of the formula at fault");
        error.Span.Should().Be(error.Node.Span, "only a product's operator stands for its node");
    }

    [Fact]
    public void AFormula_HasTheDimensionExpectedOfIt_OrAMismatchOverItsWholeText()
    {
        QuantityDimension stress = Read(UnitDimensions.SI, "MPa");

        FormulaDimensions.Check(Parse("M/(b*h0^2)"), DimensionOf, stress).Should().Be(FormulaDimensions.Check(Parse("R_b"), DimensionOf));
        FormulaDimensions.Check(Parse("M/(b*h0^2)"), DimensionOf, stress).Dimension.Should().Be(stress);
        FormulaNode moment = Parse(" N*h ");
        FormulaDimensions.Check(moment, DimensionOf, Force).Error.Should().Be(
            new FormulaDimensionError(FormulaDimensionErrorKind.Mismatch, moment, new SourceSpan(1, 3), Force * QuantityDimension.Length, Force));
        FormulaDimensions.Check(Parse("k"), DimensionOf, QuantityDimension.Length).Error!.Value.Kind.Should().Be(FormulaDimensionErrorKind.Mismatch);
        FormulaDimensions.Check(Parse("h + A_s"), DimensionOf, QuantityDimension.Length).Error!.Value.Kind.Should().Be(FormulaDimensionErrorKind.Unlike, "the first error is reported");
    }

    [Theory]
    [InlineData("25")]
    [InlineData("2*3")]
    [InlineData("max(0, 1)")]
    [InlineData("-(1e6)")]
    public void AFormulaWrittenInNumbersAlone_HasTheDimensionExpectedOfIt(string text)
    {
        FormulaDimensionResult result = FormulaDimensions.Check(Parse(text), DimensionOf, QuantityDimension.Length);

        result.Succeeded.Should().BeTrue();
        result.Dimension.Should().Be(QuantityDimension.Length, "a cover of 25 is 25 mm");
        FormulaDimensions.Check(Parse(text), DimensionOf).Dimension.Should().Be(QuantityDimension.None, "without an expected dimension it is a pure number");
    }

    [Fact]
    public void ANumberThatStandsForAQuantityInAProduct_IsSeen_AndAUnitForItIsWhatTheCheckAsksFor()
    {
        // FORMULAS.md §5.3: the width of a strip written as 1000, and a coefficient that carries a unit.
        Dictionary<string, string> units = new(StringComparer.Ordinal) { ["t"] = "mm", ["b_strip"] = "mm", ["R"] = "m", ["S"] = "-", ["n"] = "-" };
        QuantityDimension? Of(string name) => units.TryGetValue(name, out string? unit) ? Read(UnitDimensions.SI, unit) : null;

        FormulaNode strip = Parse("1000 * t^3 / 12");
        FormulaDimensions.Check(strip, Of, Read(UnitDimensions.SI, "mm⁴")).Error.Should().Be(
            new FormulaDimensionError(FormulaDimensionErrorKind.Mismatch, strip, new SourceSpan(0, 15), Read(UnitDimensions.SI, "mm³"), Read(UnitDimensions.SI, "mm⁴")));
        FormulaDimensions.Check(Parse("b_strip * t^3 / 12"), Of, Read(UnitDimensions.SI, "mm⁴")).Succeeded.Should().BeTrue();
        FormulaDimensions.Check(Parse("R^(2/3) * sqrt(S) / n"), Of, Read(UnitDimensions.SI, "m/s")).Error!.Value.Found.ToString().Should().Be("L^(2/3)");
        units["n"] = "s·m^(-1/3)";
        FormulaDimensions.Check(Parse("R^(2/3) * sqrt(S) / n"), Of, Read(UnitDimensions.SI, "m/s")).Succeeded.Should().BeTrue();
    }

    [Fact]
    public void TheDimensionOfAListAndOfATable_IsAsked_AndAKeyHasNone()
    {
        List<string> asked = [];
        QuantityDimension? Asked(string name)
        {
            asked.Add(name);
            return DimensionOf(name);
        }

        FormulaDimensions.Check(Parse("table(Cover, exposure) + sum(L)/N*h"), Asked).Succeeded.Should().BeTrue();

        asked.Should().Equal("Cover", "L", "N", "h");
    }

    [Fact]
    public void AProductOrAPowerBeyondTheRangeOfADimension_IsAnIrregularExponent()
    {
        QuantityDimension huge = QuantityDimension.Length.Pow(int.MaxValue).Pow(5000);
        QuantityDimension? Huge(string name) => name == "big" ? huge : DimensionOf(name);

        FormulaNode product = Parse("big*big");
        FormulaDimensions.Check(product, Huge).Error.Should().Be(
            new FormulaDimensionError(FormulaDimensionErrorKind.IrregularExponent, product, new SourceSpan(3, 1), QuantityDimension.None, QuantityDimension.None));
        FormulaDimensions.Check(Parse("big/(1/big)"), Huge).Error!.Value.Span.Should().Be(new SourceSpan(3, 1));
        FormulaBinary power = (FormulaBinary)Parse("big^2");
        FormulaDimensions.Check(power, Huge).Error.Should().Be(
            new FormulaDimensionError(FormulaDimensionErrorKind.IrregularExponent, power.Right, new SourceSpan(4, 1), huge, QuantityDimension.None));
        FormulaDimensions.Check(Parse("big/big"), Huge).Dimension.Should().Be(QuantityDimension.None);
    }

    [Fact]
    public void ASheet_IsCheckedInItsOrder_EachNameWithTheDimensionGiven_OrTheOneItsFormulaHas()
    {
        FormulaSheet sheet = Sheet(("area", "b*h"), ("W", "area*h/6"), ("sigma", "M/W"));
        Dictionary<string, string> units = new(Units, StringComparer.Ordinal) { ["sigma"] = "MPa" };
        List<string> asked = [];
        QuantityDimension? Of(string name)
        {
            asked.Add(name);
            return units.TryGetValue(name, out string? unit) ? Read(UnitDimensions.SI, unit) : null;
        }

        ImmutableArray<KeyValuePair<string, FormulaDimensionResult>> results = FormulaDimensions.Check(sheet, Of);

        results.Select(result => result.Key).Should().Equal("area", "W", "sigma");
        results.Select(result => result.Value.Dimension.ToString()).Should().Equal("L²", "L³", "L⁻¹·M·T⁻²");
        results.Should().OnlyContain(result => result.Value.Succeeded);
        asked.Should().Equal(["area", "b", "h", "W", "h", "sigma", "M"], "a name the sheet defines is asked once, for its own formula");
    }

    [Fact]
    public void ANameWithADimensionGiven_HasIt_ForTheFormulasAfterIt_AndOneWithNoneIsUnknownWhenItsFormulaFails()
    {
        FormulaSheet sheet = Sheet(("d", "b + h"), ("e", "d*2"), ("z", "x*2"), ("y", "z + b"), ("u", "b + M"), ("v", "u*2"), ("w", "v + b"));
        Dictionary<string, string> units = new(Units, StringComparer.Ordinal) { ["d"] = "mm²", ["z"] = "mm" };
        QuantityDimension? Of(string name) => units.TryGetValue(name, out string? unit) ? Read(UnitDimensions.SI, unit) : null;
        QuantityDimension length = QuantityDimension.Length;

        Dictionary<string, FormulaDimensionResult> results = FormulaDimensions.Check(sheet, Of).ToDictionary(StringComparer.Ordinal);

        results["d"].Error.Should().Be(new FormulaDimensionError(FormulaDimensionErrorKind.Mismatch, sheet["d"], new SourceSpan(0, 5), length, length.Pow(2)));
        results["e"].Dimension.Should().Be(length.Pow(2), "d is in mm² for the formulas after it, and its mismatch is told once");
        results["z"].Error!.Value.Name.Should().Be("x");
        results["y"].Dimension.Should().Be(length, "z is in mm though its formula cannot be checked");
        results["u"].Error!.Value.Kind.Should().Be(FormulaDimensionErrorKind.Unlike);
        results["v"].Error.Should().Be(new FormulaDimensionError(
            FormulaDimensionErrorKind.UnknownDimension, ((FormulaBinary)sheet["v"]).Left, new SourceSpan(0, 1), QuantityDimension.None, QuantityDimension.None, "u"));
        results["w"].Error!.Value.Name.Should().Be("v", "a name with no dimension given is unknown after a formula that has none");
    }

    [Fact]
    public void NullArguments_AreRefused()
    {
        FormulaNode formula = Parse("h");

        ((Action)(() => FormulaDimensions.Check((FormulaNode)null!, DimensionOf))).Should().Throw<ArgumentNullException>().WithParameterName("formula");
        ((Action)(() => FormulaDimensions.Check(formula, null!))).Should().Throw<ArgumentNullException>().WithParameterName("dimensionOf");
        ((Action)(() => FormulaDimensions.Check(null!, DimensionOf, QuantityDimension.Length))).Should().Throw<ArgumentNullException>().WithParameterName("formula");
        ((Action)(() => FormulaDimensions.Check(formula, null!, QuantityDimension.Length))).Should().Throw<ArgumentNullException>().WithParameterName("dimensionOf");
        ((Action)(() => FormulaDimensions.Check((FormulaSheet)null!, DimensionOf))).Should().Throw<ArgumentNullException>().WithParameterName("sheet");
        ((Action)(() => FormulaDimensions.Check(Sheet(("a", "h")), null!))).Should().Throw<ArgumentNullException>().WithParameterName("dimensionOf");
    }

    [Fact]
    public void AFormulaOfPureNumbers_IsAPureNumber()
    {
        FormulaTexts.Formula.Sample(text =>
        {
            FormulaNode formula = Parse(text);
            FormulaDimensionResult result = FormulaDimensions.Check(formula, _ => QuantityDimension.None);
            return result.Succeeded
                && result.Dimension.IsNone
                && FormulaDimensions.Check(formula, _ => QuantityDimension.None, QuantityDimension.None).Succeeded;
        }, iter: 500, print: text => $"\"{text}\"");
    }

    [Fact]
    public void EveryFormula_HasADimensionOrAnErrorWithinItsText_AndTheSameOneTwice()
    {
        QuantityDimension[] dimensions = [QuantityDimension.None, QuantityDimension.Length, QuantityDimension.Length.Pow(2), Force];
        string[] names = [.. FormulaTexts.Names, "L", "Δs", "T", "Cover"];

        Gen.Select(FormulaTexts.Formula, Gen.Int[0, dimensions.Length].Array[names.Length]).Sample((text, picks) =>
        {
            // A pick past the last dimension leaves the name without one.
            Dictionary<string, QuantityDimension> known = [];
            for (int index = 0; index < names.Length; index++)
            {
                if (picks[index] < dimensions.Length)
                {
                    known[names[index]] = dimensions[picks[index]];
                }
            }

            QuantityDimension? Of(string name) => known.TryGetValue(name, out QuantityDimension dimension) ? dimension : null;
            FormulaParseResult parsed = FormulaParser.Parse(text);
            FormulaDimensionResult result = FormulaDimensions.Check(parsed.Root!, Of);
            bool consistent = result.Succeeded
                || (result.Error!.Value.Span.End <= parsed.Text.Length
                    && (result.Error.Value.Name is null) == (result.Error.Value.Kind != FormulaDimensionErrorKind.UnknownDimension));
            return consistent && FormulaDimensions.Check(parsed.Root!, Of) == result;
        }, iter: 500, print: sample => $"\"{sample.Item1}\"");
    }

    private static FormulaNode Parse(string text)
    {
        FormulaParseResult parsed = FormulaParser.Parse(text);
        parsed.Succeeded.Should().BeTrue(text + " reads");
        return parsed.Root!;
    }

    private static FormulaSheet Sheet(params (string Name, string Text)[] formulas)
    {
        FormulaSheetResult result = FormulaSheet.Create(formulas.Select(formula => KeyValuePair.Create(formula.Name, Parse(formula.Text))));
        result.Error.Should().BeNull();
        return result.Sheet!;
    }

    private static QuantityDimension Read(UnitDimensions units, string unit)
    {
        units.TryParse(unit, out QuantityDimension dimension).Should().BeTrue(unit + " reads");
        return dimension;
    }

    private static QuantityDimension? DimensionOf(string name) => Units.TryGetValue(name, out string? unit) ? Read(UnitDimensions.SI, unit) : null;
}
