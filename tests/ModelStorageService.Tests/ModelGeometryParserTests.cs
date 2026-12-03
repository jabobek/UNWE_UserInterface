using System.Globalization;
using System.Numerics;
using System.Text;
using ModelStorageService.Services;

namespace ModelStorageService.Tests;

public class ModelGeometryParserTests
{
    private static readonly (Vector3 A, Vector3 B, Vector3 C)[] CubeTriangles = CreateCubeTriangles(10f);

    private static (Vector3 A, Vector3 B, Vector3 C)[] CreateCubeTriangles(float size)
    {
        var p000 = new Vector3(0, 0, 0);
        var p100 = new Vector3(size, 0, 0);
        var p110 = new Vector3(size, size, 0);
        var p010 = new Vector3(0, size, 0);
        var p001 = new Vector3(0, 0, size);
        var p101 = new Vector3(size, 0, size);
        var p111 = new Vector3(size, size, size);
        var p011 = new Vector3(0, size, size);

        return
        [
            // Bottom (z = 0)
            (p000, p110, p100), (p000, p010, p110),
            // Top (z = size)
            (p001, p101, p111), (p001, p111, p011),
            // Front (y = 0)
            (p000, p100, p101), (p000, p101, p001),
            // Back (y = size)
            (p010, p111, p110), (p010, p011, p111),
            // Left (x = 0)
            (p000, p001, p011), (p000, p011, p010),
            // Right (x = size)
            (p100, p110, p111), (p100, p111, p101)
        ];
    }

    private static MemoryStream BuildBinaryStl(float size)
    {
        var triangles = CreateCubeTriangles(size);
        var ms = new MemoryStream();
        using (var writer = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true))
        {
            writer.Write(new byte[80]);
            writer.Write((uint)triangles.Length);
            foreach (var (a, b, c) in triangles)
            {
                // Facet normal (ignored by parser)
                writer.Write(0f);
                writer.Write(0f);
                writer.Write(0f);

                WriteVec(writer, a);
                WriteVec(writer, b);
                WriteVec(writer, c);
                writer.Write((ushort)0);
            }
        }
        ms.Position = 0;
        return ms;
    }

    private static void WriteVec(BinaryWriter writer, Vector3 v)
    {
        writer.Write(v.X);
        writer.Write(v.Y);
        writer.Write(v.Z);
    }

    private static MemoryStream BuildAsciiStl(float size)
    {
        var triangles = CreateCubeTriangles(size);
        var sb = new StringBuilder();
        sb.AppendLine("solid cube");
        foreach (var (a, b, c) in triangles)
        {
            sb.AppendLine("  facet normal 0 0 0");
            sb.AppendLine("    outer loop");
            sb.AppendLine(FormattableString.Invariant($"      vertex {a.X} {a.Y} {a.Z}"));
            sb.AppendLine(FormattableString.Invariant($"      vertex {b.X} {b.Y} {b.Z}"));
            sb.AppendLine(FormattableString.Invariant($"      vertex {c.X} {c.Y} {c.Z}"));
            sb.AppendLine("    endloop");
            sb.AppendLine("  endfacet");
        }
        sb.AppendLine("endsolid cube");
        return new MemoryStream(Encoding.UTF8.GetBytes(sb.ToString()));
    }

    private static MemoryStream BuildCubeObj(float size)
    {
        string s = size.ToString(CultureInfo.InvariantCulture);
        string obj = $"""
            # Unit cube
            v 0 0 0
            v {s} 0 0
            v {s} {s} 0
            v 0 {s} 0
            v 0 0 {s}
            v {s} 0 {s}
            v {s} {s} {s}
            v 0 {s} {s}
            f 1 3 2
            f 1 4 3
            f 5 6 7
            f 5 7 8
            f 1 2 6 5
            f 4 7 3
            f 4 8 7
            f 1 5 8 4
            f 2 3 7 6
            """;
        return new MemoryStream(Encoding.UTF8.GetBytes(obj));
    }

    [Fact]
    public void Parse_BinaryStl_ComputesExpectedMetrics()
    {
        using var stream = BuildBinaryStl(10f);
        var metrics = ModelGeometryParser.Parse(stream, "STL", "mm");

        Assert.Equal(12, metrics.TriangleCount);
        Assert.Equal(1.0000m, metrics.VolumeCm3);
        Assert.Equal(6.0000m, metrics.SurfaceAreaCm2);
        Assert.Equal(10.0000m, metrics.DimXMm);
        Assert.Equal(10.0000m, metrics.DimYMm);
        Assert.Equal(10.0000m, metrics.DimZMm);
    }

    [Fact]
    public void Parse_AsciiStl_ComputesExpectedMetrics()
    {
        using var stream = BuildAsciiStl(10f);
        var metrics = ModelGeometryParser.Parse(stream, "STL", "mm");

        Assert.Equal(12, metrics.TriangleCount);
        Assert.Equal(1.0000m, metrics.VolumeCm3);
        Assert.Equal(6.0000m, metrics.SurfaceAreaCm2);
        Assert.Equal(10.0000m, metrics.DimXMm);
        Assert.Equal(10.0000m, metrics.DimYMm);
        Assert.Equal(10.0000m, metrics.DimZMm);
    }

    [Fact]
    public void Parse_ObjWithQuads_FanTriangulatesAndComputesExpectedMetrics()
    {
        using var stream = BuildCubeObj(10f);
        var metrics = ModelGeometryParser.Parse(stream, "OBJ", "mm");

        Assert.Equal(12, metrics.TriangleCount);
        Assert.Equal(1.0000m, metrics.VolumeCm3);
        Assert.Equal(6.0000m, metrics.SurfaceAreaCm2);
        Assert.Equal(10.0000m, metrics.DimXMm);
        Assert.Equal(10.0000m, metrics.DimYMm);
        Assert.Equal(10.0000m, metrics.DimZMm);
    }

    [Theory]
    [InlineData("mm", 10f)]
    [InlineData("cm", 1f)]
    [InlineData("m", 0.01f)]
    public void Parse_UnitConversions_NormalizeToMillimetersAndCubicCentimeters(string unit, float sideLength)
    {
        using var stlStream = BuildBinaryStl(sideLength);
        var stlMetrics = ModelGeometryParser.Parse(stlStream, "STL", unit);

        Assert.Equal(1.0000m, stlMetrics.VolumeCm3);
        Assert.Equal(6.0000m, stlMetrics.SurfaceAreaCm2);
        Assert.Equal(10.0000m, stlMetrics.DimXMm);
        Assert.Equal(10.0000m, stlMetrics.DimYMm);
        Assert.Equal(10.0000m, stlMetrics.DimZMm);

        using var objStream = BuildCubeObj(sideLength);
        var objMetrics = ModelGeometryParser.Parse(objStream, "OBJ", unit);

        Assert.Equal(1.0000m, objMetrics.VolumeCm3);
        Assert.Equal(6.0000m, objMetrics.SurfaceAreaCm2);
        Assert.Equal(10.0000m, objMetrics.DimXMm);
    }

    [Theory]
    [InlineData("GLB", "mm")]
    [InlineData("STEP", "mm")]
    [InlineData("STL", "inch")]
    public void Parse_UnsupportedFormatOrUnit_ThrowsInvalidDataException(string format, string unit)
    {
        using var stream = BuildAsciiStl(10f);
        Assert.Throws<InvalidDataException>(() => ModelGeometryParser.Parse(stream, format, unit));
    }

    [Fact]
    public void Parse_EmptyOrInvalidStl_ThrowsInvalidDataException()
    {
        using var emptyStream = new MemoryStream(Encoding.UTF8.GetBytes("solid empty\nendsolid"));
        Assert.Throws<InvalidDataException>(() => ModelGeometryParser.Parse(emptyStream, "STL", "mm"));
    }

    [Fact]
    public void Parse_ObjWithoutFaces_ThrowsInvalidDataException()
    {
        using var objStream = new MemoryStream(Encoding.UTF8.GetBytes("v 0 0 0\nv 1 0 0\nv 0 1 0\n"));
        Assert.Throws<InvalidDataException>(() => ModelGeometryParser.Parse(objStream, "OBJ", "mm"));
    }
}
