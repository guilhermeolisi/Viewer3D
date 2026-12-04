using System.Globalization;
using System.Text;

namespace Viewer3D.Tests;

/// <summary>
/// Large meshes written the way common exporters write them: a Blender header, a <c>mtllib</c> that names a file that is
/// not there, <c>usemtl</c> for a material with no file, smoothing groups, one normal per vertex and <c>v//vn</c> corners,
/// triangles and quads mixed. The triangle counts are those of real scanned models of animals (about 7,000 to 160,000
/// triangles), so the tests say which of them the reader takes with the default limits and which it refuses.
/// </summary>
public class ObjReaderGeneratedMeshTests
{
    public enum FaceForm
    {
        Triangles,
        Quads,
        Mixed,
    }

    sealed record Mesh(string Text, int Triangles, int Vertices);

    // A flat grid, row by row, `width` quads per row. A face is written as one quad or as two triangles, by `form`;
    // an odd triangle count ends with one triangle. The vertices of the last rows that no face uses are still declared,
    // and they count as vertices.
    static Mesh Generate(int triangles, FaceForm form, int width = 400, string materialFile = "model.mtl", string material = "STL")
    {
        int quads = triangles / 2;
        bool extraTriangle = triangles % 2 == 1;
        int cells = quads + (extraTriangle ? 1 : 0);
        int rows = (cells + width - 1) / width;
        int columns = width + 1;
        int vertices = columns * (rows + 1);

        var text = new StringBuilder(vertices * 40 + cells * 40);
        text.Append("# Blender v2.83.0 OBJ File: ''\n# www.blender.org\n");
        text.Append("mtllib ").Append(materialFile).Append('\n');
        text.Append("o Model\n");
        for (int r = 0; r <= rows; r++)
            for (int c = 0; c < columns; c++)
                text.Append(CultureInfo.InvariantCulture, $"v {c * 0.01:0.######} {r * 0.01:0.######} {(c + r) % 7 * 0.001:0.######}\n");
        for (int i = 0; i < vertices; i++)
            text.Append("vn 0.0000 0.0000 1.0000\n");
        text.Append("usemtl ").Append(material).Append('\n');
        text.Append("s 1\n");
        for (int q = 0; q < cells; q++)
        {
            int r = q / width;
            int c = q % width;
            int a = r * columns + c + 1;
            int b = a + 1;
            int d = a + columns;
            int e = d + 1;
            if (extraTriangle && q == cells - 1)
            {
                Face(text, a, b, e);
                continue;
            }
            bool asQuad = form switch
            {
                FaceForm.Quads => true,
                FaceForm.Triangles => false,
                _ => q % 3 != 0,
            };
            if (asQuad)
            {
                text.Append(CultureInfo.InvariantCulture, $"f {a}//{a} {b}//{b} {e}//{e} {d}//{d}\n");
            }
            else
            {
                Face(text, a, b, e);
                Face(text, a, e, d);
            }
        }
        return new Mesh(text.ToString(), triangles, vertices);
    }

    static void Face(StringBuilder text, int a, int b, int c) =>
        text.Append(CultureInfo.InvariantCulture, $"f {a}//{a} {b}//{b} {c}//{c}\n");

    // The material file of a model exported with a texture: opacity, no diffuse color, and a texture map.
    const string TextureOnlyMtl = """
        # Blender MTL File: 'None'
        # Material Count: 1

        newmtl Skin
        Ns 225.000000
        Ka 1.000000 1.000000 1.000000
        Ks 0.500000 0.500000 0.500000
        Ke 0.000000 0.000000 0.000000
        Ni 1.450000
        d 1.000000
        illum 2
        map_Kd .
        """;

    static ObjModel Read(Mesh mesh, Func<string, TextReader?>? materials = null, ObjReadOptions? options = null) =>
        ObjReader.Read(new StringReader(mesh.Text), materials ?? (_ => null), options);

    [Theory]
    [InlineData(67_862, FaceForm.Triangles)]
    [InlineData(12_253, FaceForm.Mixed)]
    [InlineData(6_946, FaceForm.Mixed)]
    [InlineData(99_999, FaceForm.Quads)]
    public void BelowTheDefaultCeiling_IsReadWithEveryTriangle(int triangles, FaceForm form)
    {
        Mesh mesh = Generate(triangles, form);

        ObjModel model = Read(mesh);

        Assert.Equal(mesh.Triangles, model.TriangleCount);
        Assert.Equal(mesh.Vertices, model.VertexCount);
        Assert.Equal(mesh.Triangles, model.Meshes.Sum(m => m.TriangleCount));
    }

    [Fact]
    public void MissingMaterialFileAndMaterial_AreWarnings_NotARefusal()
    {
        Mesh mesh = Generate(67_862, FaceForm.Triangles);

        ObjModel model = Read(mesh);

        Assert.Equal(
        [
            "The material file 'model.mtl' was not read; its faces use the default color.",
            "The material 'STL' was not found; its faces use the default color.",
        ], model.Warnings);
        MeshItem only = Assert.Single(model.Meshes);
        Assert.Equal(ObjReadOptions.Default.DefaultColor, only.Color);
    }

    [Fact]
    public void TextureOnlyMaterial_UsesTheDefaultColorWithItsOpacity_AndSaysWhy()
    {
        Mesh mesh = Generate(12_253, FaceForm.Mixed, material: "Skin");

        ObjModel model = Read(mesh, name => name == "model.mtl" ? new StringReader(TextureOnlyMtl) : null);

        Assert.Equal(
        [
            "Material 'Skin' uses a texture (map_Kd); textures are not read.",
            "Material 'Skin' has no diffuse color (Kd); its faces use the default color.",
        ], model.Warnings);
        Rgba fallback = ObjReadOptions.Default.DefaultColor;
        Assert.Equal(new Rgba(fallback.R, fallback.G, fallback.B, 255), Assert.Single(model.Meshes).Color);
    }

    [Fact]
    public void AboveTheDefaultCeiling_IsRefusedWithTheCount_AndReadWithAHigherCeiling()
    {
        Mesh mesh = Generate(157_568, FaceForm.Quads);

        ObjReadException refused = Assert.Throws<ObjReadException>(() => Read(mesh));
        Assert.Equal(ObjReadError.TooManyTriangles, refused.Reason);
        Assert.Equal(157_568, refused.Count);
        Assert.Equal("This model has 157,568 triangles; the viewer draws at most 100,000. Simplify the mesh and try again.",
            refused.Message);

        ObjModel model = Read(mesh, options: new ObjReadOptions { MaxTriangles = 250_000, MaxVertices = 750_000 });
        Assert.Equal(157_568, model.TriangleCount);
        Assert.Equal(mesh.Vertices, model.VertexCount);
    }

    [Fact]
    public void AboveTheHigherCeiling_IsStillRefused()
    {
        Mesh mesh = Generate(320_000, FaceForm.Quads);

        ObjReadException refused = Assert.Throws<ObjReadException>(
            () => Read(mesh, options: new ObjReadOptions { MaxTriangles = 250_000, MaxVertices = 750_000 }));

        Assert.Equal(ObjReadError.TooManyTriangles, refused.Reason);
        Assert.Equal(320_000, refused.Count);
    }
}
