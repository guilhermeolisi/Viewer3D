namespace Viewer3D.Tests;

/// <summary>
/// Materials without a diffuse color (<c>Kd</c>) and materials with texture maps: the faces take the default color, the
/// opacity the material gives is kept, and the warnings say what was not read.
/// </summary>
public class ObjReaderMaterialTests
{
    const string Triangle = """
        mtllib m.mtl
        v 0 0 0
        v 1 0 0
        v 0 1 0
        usemtl A
        f 1 2 3
        """;

    static readonly Rgba Default = new(10, 20, 30);

    static ObjModel Read(string mtl) =>
        ObjReader.Read(new StringReader(Triangle), name => name == "m.mtl" ? new StringReader(mtl) : null,
            new ObjReadOptions { DefaultColor = Default });

    [Fact]
    public void NoKd_UsesTheDefaultColor_AndWarns()
    {
        ObjModel model = Read("newmtl A\nNs 10\n");

        Assert.Equal(Default, Assert.Single(model.Meshes).Color);
        Assert.Equal(["Material 'A' has no diffuse color (Kd); its faces use the default color."], model.Warnings);
    }

    [Fact]
    public void NoKd_KeepsTheOpacityOfD()
    {
        ObjModel model = Read("newmtl A\nd 0.5\n");

        Assert.Equal(new Rgba(10, 20, 30, 128), Assert.Single(model.Meshes).Color);
    }

    [Fact]
    public void NoKd_KeepsTheOpacityOfTr()
    {
        ObjModel model = Read("newmtl A\nTr 0.75\n");

        Assert.Equal(new Rgba(10, 20, 30, 64), Assert.Single(model.Meshes).Color);
    }

    [Fact]
    public void MapKdWithADotForAPath_IsATextureWarning_AndTheColorIsTheDefault()
    {
        ObjModel model = Read("newmtl A\nd 1.000000\nmap_Kd .\n");

        Assert.Equal(new Rgba(10, 20, 30, 255), Assert.Single(model.Meshes).Color);
        Assert.Equal(
        [
            "Material 'A' uses a texture (map_Kd); textures are not read.",
            "Material 'A' has no diffuse color (Kd); its faces use the default color.",
        ], model.Warnings);
    }

    [Fact]
    public void MapKdAndMapD_WarnOncePerMapAndMaterial()
    {
        ObjModel model = Read("newmtl A\nKd 1 0 0\nmap_Kd a.png\nmap_Kd b.png\nmap_d a.png\n");

        Assert.Equal(new Rgba(255, 0, 0, 255), Assert.Single(model.Meshes).Color);
        Assert.Equal(
        [
            "Material 'A' uses a texture (map_Kd); textures are not read.",
            "Material 'A' uses a texture (map_d); textures are not read.",
        ], model.Warnings);
    }

    [Fact]
    public void WithKd_IsReadAsBefore_WithoutWarnings()
    {
        ObjModel model = Read("newmtl A\nKd 0 0.5 1\nd 0.25\n");

        Assert.Equal(new Rgba(0, 128, 255, 64), Assert.Single(model.Meshes).Color);
        Assert.Empty(model.Warnings);
    }

    [Fact]
    public void KdOfOneMaterial_DoesNotCarryToTheNext()
    {
        const string twoTriangles = """
            mtllib m.mtl
            v 0 0 0
            v 1 0 0
            v 0 1 0
            usemtl A
            f 1 2 3
            usemtl B
            f 1 3 2
            """;

        ObjModel model = ObjReader.Read(new StringReader(twoTriangles),
            name => name == "m.mtl" ? new StringReader("newmtl A\nKd 1 0 0\nnewmtl B\nmap_Kd b.png\n") : null,
            new ObjReadOptions { DefaultColor = Default });

        Assert.Equal(new Rgba(255, 0, 0, 255), model.Meshes[0].Color);
        Assert.Equal(Default, model.Meshes[1].Color);
        Assert.Equal(
        [
            "Material 'B' uses a texture (map_Kd); textures are not read.",
            "Material 'B' has no diffuse color (Kd); its faces use the default color.",
        ], model.Warnings);
    }
}
