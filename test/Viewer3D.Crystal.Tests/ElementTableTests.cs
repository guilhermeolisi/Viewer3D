namespace Viewer3D.Crystal.Tests;

public class ElementTableTests
{
    [Fact]
    public void EveryElementFrom1To118_HasAColorAndAPositiveRadius()
    {
        IReadOnlyList<ElementInfo> all = ElementTable.All;

        Assert.Equal(118, all.Count);
        for (int z = 1; z <= 118; z++)
        {
            ElementInfo e = all[z - 1];
            Assert.Equal(z, e.Z);
            Assert.True(e.Radius > 0, e.Symbol);
            Assert.Equal(255, e.Color.A);
        }
    }

    [Fact]
    public void Symbols_AreUniqueAndNormalized()
    {
        IReadOnlyList<ElementInfo> all = ElementTable.All;

        Assert.Equal(all.Count, all.Select(e => e.Symbol).Distinct(StringComparer.Ordinal).Count());
        Assert.All(all, e => Assert.Equal(ElementTable.Normalize(e.Symbol), e.Symbol));
        Assert.True(ElementTable.TryGet("CA", out ElementInfo ca));
        Assert.Equal("Ca", ca.Symbol);
        Assert.True(ElementTable.TryGet("fe3+", out ElementInfo fe));
        Assert.Equal(26, fe.Z);
        Assert.True(ElementTable.TryGet(" O2- ", out ElementInfo o));
        Assert.Equal(8, o.Z);
        Assert.False(ElementTable.TryGet("Xx", out _));
        Assert.False(ElementTable.TryGet("", out _));
    }

    [Fact]
    public void Radius_IsMetallicForMetals_AndCovalentForTheOthers()
    {
        // Metalico (pymatgen): Fe 1,277, Cu 1,278. Covalente (Cordero 2008): O 0,66, F 0,57, Si 1,11.
        Assert.True(ElementTable.TryGet("Fe", out ElementInfo fe));
        Assert.True(fe.IsMetal);
        Assert.Equal(1.277, fe.Radius, 1e-9);
        Assert.True(ElementTable.TryGet("Cu", out ElementInfo cu));
        Assert.Equal(1.278, cu.Radius, 1e-9);
        Assert.True(ElementTable.TryGet("O", out ElementInfo o));
        Assert.False(o.IsMetal);
        Assert.Equal(0.66, o.Radius, 1e-9);
        Assert.True(ElementTable.TryGet("F", out ElementInfo f));
        Assert.Equal(0.57, f.Radius, 1e-9);
        Assert.True(ElementTable.TryGet("Si", out ElementInfo si));
        Assert.False(si.IsMetal);
        Assert.Equal(1.11, si.Radius, 1e-9);
    }

    [Fact]
    public void ElementsWithoutAReferenceValue_AreMarkedEstimated()
    {
        Assert.True(ElementTable.TryGet("Og", out ElementInfo og));
        Assert.True(og.IsEstimated);
        Assert.True(ElementTable.TryGet("Ca", out ElementInfo ca));
        Assert.False(ca.IsEstimated);
        Assert.All(ElementTable.All.Where(e => e.Z <= 96), e => Assert.False(e.IsEstimated, e.Symbol));
    }

    // Oraculo: analitico, single-bond covalent radii R1 of Pyykko and Atsumi, Chem. Eur. J. 15 (2009) 186-197, in pm:
    // Nh 136, Fl 143, Mc 162, Lv 175, Ts 165, Og 157; Fm 167 and Mt 129 for the range that already had them. The csv
    // keeps three decimals, so the values are exact.
    [Theory]
    [InlineData("Fm", 1.67)]
    [InlineData("Mt", 1.29)]
    [InlineData("Nh", 1.36)]
    [InlineData("Fl", 1.43)]
    [InlineData("Mc", 1.62)]
    [InlineData("Lv", 1.75)]
    [InlineData("Ts", 1.65)]
    [InlineData("Og", 1.57)]
    public void TransactinideRadii_FollowPyykkoAtsumi(string symbol, double radius)
    {
        Assert.True(ElementTable.TryGet(symbol, out ElementInfo e));
        Assert.Equal(radius, e.Radius, 1e-9);
    }

    [Fact]
    public void Estimated_MarksOnlyTheColorsTheJmolSchemeDoesNotList()
    {
        // Past Z 96 every radius has a reference, so only the neutral gray (808080) marks an estimate.
        Rgba gray = ElementTable.All.Single(e => e.Symbol == "Og").Color;
        Assert.All(ElementTable.All, e => Assert.Equal(e.Color == gray, e.IsEstimated));
        Assert.True(ElementTable.TryGet("Mt", out ElementInfo mt));
        Assert.False(mt.IsEstimated);
    }
}
