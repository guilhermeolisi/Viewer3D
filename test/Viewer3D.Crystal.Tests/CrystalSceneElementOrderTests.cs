using System.Collections.Immutable;

namespace Viewer3D.Crystal.Tests;

/// <summary>
/// <see cref="AtomColorScheme.ElementOrder"/>: one palette color per element, by first appearance in the structure, the
/// same in the atoms, the sectors, the element legend and the color legend, and never repeated up to 50 elements.
/// </summary>
public class CrystalSceneElementOrderTests
{
    static readonly CrystalSceneBuilder Builder = new();
    static readonly CrystalAppearance ByOrder = CrystalAppearance.Default with { ColorScheme = AtomColorScheme.ElementOrder };
    static readonly CrystalSceneOptions Plain = new() { ShowBoundaryAtoms = false, CompleteCoordination = false };

    // The palette, written out here: the ten categorical colors, then mixed with white at 0.40.
    static readonly Rgba First = new(31, 119, 180);
    static readonly Rgba Second = new(255, 127, 14);

    static IEnumerable<(SphereItem Sphere, CrystalItemInfo Info)> Spheres(CrystalScene scene)
        => scene.Scene.Items.OfType<SphereItem>().Select(i => (i, scene.Lookup(i.Id)!));

    // One atom per element, each on its own site, along the diagonal of a cubic cell.
    static CrystalStructure Elements(params string[] elements)
    {
        var atoms = elements.Select((e, k) => new CrystalAtom(e + "1", e, 0.01 + 0.98 * k / elements.Length, 0.5, 0.5)
        {
            SiteIndex = k,
            SourceIndex = k,
        }).ToArray();
        return new CrystalStructure(new CrystalCell(20, 20, 20, 90, 90, 90), atoms, []);
    }

    [Fact]
    public void FirstElementOfTheList_TakesTheFirstColor_AndSitesOfOneElementShareIt()
    {
        CrystalStructure s = Fixtures.Fluorite();

        CrystalScene scene = Builder.Build(s, Plain, ByOrder);

        Assert.All(Spheres(scene), a =>
            Assert.Equal(s.Atoms[a.Info.AtomIndex].Element == "Ca" ? First : Second, a.Sphere.Color));
    }

    [Fact]
    public void ListOrderDecides_NotTheAtomicNumber()
    {
        CrystalStructure s = Elements("O", "Fe", "H");

        CrystalScene scene = Builder.Build(s, Plain, ByOrder);

        Assert.Equal(["O", "Fe", "H"], scene.Legend.Select(e => e.Element));
        Assert.Equal(["O", "Fe", "H"], scene.ColorLegend.Select(e => e.Text));
        Assert.Equal(First, scene.Legend[0].Color);
        Assert.Equal(Second, scene.Legend[1].Color);
    }

    [Fact]
    public void FigureLegendAndColorLegend_GiveEachElementTheSameColor()
    {
        CrystalStructure s = Elements("Si", "O", "Al", "Na", "K", "Ca", "Mg", "Fe", "Ti", "Mn", "P", "S");

        CrystalScene scene = Builder.Build(s, Plain, ByOrder);

        var byElement = scene.Legend.ToDictionary(e => e.Element, e => e.Color);
        Assert.Equal(12, byElement.Count);
        Assert.Equal(12, byElement.Values.Distinct().Count());
        Assert.Equal(scene.Legend.Select(e => (e.Element, e.Color)), scene.ColorLegend.Select(e => (e.Text, e.Color)));
        Assert.All(Spheres(scene), a => Assert.Equal(byElement[s.Atoms[a.Info.AtomIndex].Element], a.Sphere.Color));
    }

    [Fact]
    public void FiftyElements_GiveFiftyDistinctColors()
    {
        string[] symbols = ElementTable.All.Take(50).Select(e => e.Symbol).ToArray();
        CrystalStructure s = Elements(symbols);

        CrystalScene scene = Builder.Build(s, Plain, ByOrder);

        Assert.Equal(50, scene.Legend.Count);
        Assert.Equal(50, scene.Legend.Select(e => e.Color).Distinct().Count());
    }

    [Fact]
    public void HidingAnElement_DoesNotChangeTheColorsOfTheOthers()
    {
        CrystalStructure s = Elements("O", "Fe", "H");
        var hideO = ByOrder with
        {
            ByElement = ImmutableDictionary<string, AtomStyle>.Empty.Add("O", new AtomStyle { Visible = false }),
        };

        CrystalScene all = Builder.Build(s, Plain, ByOrder);
        CrystalScene some = Builder.Build(s, Plain, hideO);

        Assert.Equal(["Fe", "H"], some.Legend.Select(e => e.Element));
        Assert.Equal(all.Legend[1].Color, some.Legend[0].Color);
        Assert.Equal(all.Legend[2].Color, some.Legend[1].Color);
    }

    [Fact]
    public void SharedSite_KeepsItsSectors_InTheOrderColors_AndAShareOnlyElementGetsAColor()
    {
        // Fe alone on the first site; the second site shared by Mn and Co, and Co appears nowhere else.
        var atoms = new[]
        {
            new CrystalAtom("Fe1", "Fe", 0.1, 0.5, 0.5) { SiteIndex = 0, SourceIndex = 0 },
            new CrystalAtom("M2", "Mn", 0.6, 0.5, 0.5)
            {
                SiteIndex = 1,
                SourceIndex = 1,
                Shares = [new ElementShare("Mn", 0.7), new ElementShare("Co", 0.3)],
            },
        };
        var s = new CrystalStructure(new CrystalCell(10, 10, 10, 90, 90, 90), atoms, []);

        CrystalScene scene = Builder.Build(s, Plain, ByOrder);

        Assert.Equal(["Fe", "Mn", "Co"], scene.Legend.Select(e => e.Element));
        var colors = scene.Legend.ToDictionary(e => e.Element, e => e.Color);
        Assert.Equal(3, colors.Values.Distinct().Count());
        SphereItem shared = Spheres(scene).Single(a => a.Info.AtomIndex == 1).Sphere;
        Assert.NotNull(shared.Sectors);
        Assert.Equal([colors["Mn"], colors["Co"]], shared.Sectors!.Select(x => x.Color));
        Assert.Equal([0.7f, 0.3f], shared.Sectors!.Select(x => x.Fraction));
    }

    [Fact]
    public void ElementColorRule_StillWins()
    {
        CrystalStructure s = Elements("O", "Fe");
        var red = new Rgba(255, 0, 0);
        var app = ByOrder with
        {
            ByElement = ImmutableDictionary<string, AtomStyle>.Empty.Add("Fe", new AtomStyle { Color = red }),
        };

        CrystalScene scene = Builder.Build(s, Plain, app);

        Assert.Equal(red, scene.Legend.Single(e => e.Element == "Fe").Color);
        Assert.Equal(First, scene.Legend.Single(e => e.Element == "O").Color);
    }

    [Fact]
    public void ElementOrderColors_GiveTheColorsOfTheScene_ForAListOfAtomRows()
    {
        // Fe alone, then a site shared by Mn and Co, then a void that takes no place.
        var atoms = new[]
        {
            new CrystalAtom("Fe1", "Fe", 0.1, 0.5, 0.5) { SiteIndex = 0, SourceIndex = 0 },
            new CrystalAtom("M2", "Mn", 0.4, 0.5, 0.5)
            {
                SiteIndex = 1,
                SourceIndex = 1,
                Shares = [new ElementShare("Mn", 0.7), new ElementShare("Co", 0.3)],
            },
            new CrystalAtom("V1", "Xe", 0.8, 0.5, 0.5) { SiteIndex = 2, SourceIndex = 2, IsVoid = true },
        };
        var s = new CrystalStructure(new CrystalCell(10, 10, 10, 90, 90, 90), atoms, []);

        IReadOnlyDictionary<string, Rgba> colors = CrystalAppearance.ElementOrderColors(s.Atoms);
        CrystalScene scene = Builder.Build(s, Plain, ByOrder);

        Assert.Equal(new HashSet<string> { "Fe", "Mn", "Co" }, colors.Keys.ToHashSet());
        Assert.Equal(First, colors["Fe"]);
        Assert.Equal(Second, colors["Mn"]);
        Assert.All(scene.Legend, e => Assert.Equal(e.Color, colors[e.Element]));
    }

    [Fact]
    public void ElementAndSiteSchemes_AreUnchanged()
    {
        CrystalStructure s = Fixtures.Fluorite();

        CrystalScene element = Builder.Build(s, Plain, CrystalAppearance.Default);
        CrystalScene site = Builder.Build(s, Plain, CrystalAppearance.Default with { ColorScheme = AtomColorScheme.Site });

        Assert.True(ElementTable.TryGet("Ca", out ElementInfo ca));
        Assert.All(Spheres(element).Where(a => s.Atoms[a.Info.AtomIndex].Element == "Ca"), a => Assert.Equal(ca.Color, a.Sphere.Color));
        Assert.Equal([First, Second], site.ColorLegend.Select(e => e.Color));
    }
}
