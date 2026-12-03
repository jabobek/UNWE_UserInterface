using System.Globalization;
using System.Numerics;
using System.Text;
using ModelStorageService.Models;

namespace ModelStorageService.Services;

public static class ModelGeometryParser
{
    private const int MaxTriangleCount = 20_000_000;

    public static GeometryMetrics Parse(Stream stream, string fileFormat, string unit)
    {
        double unitScaleToMm = unit.ToLowerInvariant() switch
        {
            "mm" => 1.0,
            "cm" => 10.0,
            "m" => 1000.0,
            _ => throw new InvalidDataException("Unsupported unit. Allowed values: mm, cm, m.")
        };

        return fileFormat.ToUpperInvariant() switch
        {
            "STL" => ParseStl(stream, unitScaleToMm),
            "OBJ" => ParseObj(stream, unitScaleToMm),
            _ => throw new InvalidDataException("Unsupported file format. Only STL and OBJ are allowed.")
        };
    }

    private static GeometryMetrics ParseStl(Stream stream, double scale)
    {
        if (stream.Length < 15)
        {
            throw new InvalidDataException("STL file is too small or empty.");
        }

        // Disambiguate binary vs ASCII STL using exact binary byte length
        if (stream.Length >= 84)
        {
            stream.Position = 80;
            using var reader = new BinaryReader(stream, Encoding.ASCII, leaveOpen: true);
            uint triCount = reader.ReadUInt32();
            if (triCount > 0 && triCount <= MaxTriangleCount && stream.Length == 84L + (long)triCount * 50L)
            {
                return ParseBinaryStl(reader, triCount, scale);
            }
        }

        stream.Position = 0;
        return ParseAsciiStl(stream, scale);
    }

    private static GeometryMetrics ParseBinaryStl(BinaryReader reader, uint triangleCount, double scale)
    {
        var acc = new MetricsAccumulator();

        for (uint i = 0; i < triangleCount; i++)
        {
            // Skip 12-byte facet normal
            reader.ReadSingle();
            reader.ReadSingle();
            reader.ReadSingle();

            Vector3 v0 = ReadVector3(reader, scale);
            Vector3 v1 = ReadVector3(reader, scale);
            Vector3 v2 = ReadVector3(reader, scale);

            // Skip 2-byte attribute byte count
            reader.ReadUInt16();

            acc.AddTriangle(v0, v1, v2);
        }

        return acc.Build();
    }

    private static Vector3 ReadVector3(BinaryReader reader, double scale)
    {
        float x = (float)(reader.ReadSingle() * scale);
        float y = (float)(reader.ReadSingle() * scale);
        float z = (float)(reader.ReadSingle() * scale);
        return new Vector3(x, y, z);
    }

    private static GeometryMetrics ParseAsciiStl(Stream stream, double scale)
    {
        var acc = new MetricsAccumulator();
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);

        var vertices = new Vector3[3];
        int vertexIndex = 0;
        string? line;

        while ((line = reader.ReadLine()) is not null)
        {
            ReadOnlySpan<char> trimmed = line.AsSpan().Trim();
            if (!trimmed.StartsWith("vertex", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string[] parts = trimmed.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 4)
            {
                throw new InvalidDataException("Malformed vertex line in ASCII STL.");
            }

            float x = float.Parse(parts[1], CultureInfo.InvariantCulture) * (float)scale;
            float y = float.Parse(parts[2], CultureInfo.InvariantCulture) * (float)scale;
            float z = float.Parse(parts[3], CultureInfo.InvariantCulture) * (float)scale;
            vertices[vertexIndex++] = new Vector3(x, y, z);

            if (vertexIndex == 3)
            {
                acc.AddTriangle(vertices[0], vertices[1], vertices[2]);
                vertexIndex = 0;
                if (acc.TriangleCount > MaxTriangleCount)
                {
                    throw new InvalidDataException("STL exceeds maximum allowed triangle count.");
                }
            }
        }

        if (acc.TriangleCount == 0 || vertexIndex != 0)
        {
            throw new InvalidDataException("Invalid or empty ASCII STL file.");
        }

        return acc.Build();
    }

    private static GeometryMetrics ParseObj(Stream stream, double scale)
    {
        var vertices = new List<Vector3>();
        var acc = new MetricsAccumulator();

        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        string? line;

        while ((line = reader.ReadLine()) is not null)
        {
            string trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
            {
                continue;
            }

            if (trimmed.StartsWith("v ", StringComparison.Ordinal) || trimmed.StartsWith("v\t", StringComparison.Ordinal))
            {
                string[] parts = trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 4)
                {
                    throw new InvalidDataException("Malformed vertex in OBJ file.");
                }

                float x = float.Parse(parts[1], CultureInfo.InvariantCulture) * (float)scale;
                float y = float.Parse(parts[2], CultureInfo.InvariantCulture) * (float)scale;
                float z = float.Parse(parts[3], CultureInfo.InvariantCulture) * (float)scale;
                vertices.Add(new Vector3(x, y, z));
            }
            else if (trimmed.StartsWith("f ", StringComparison.Ordinal) || trimmed.StartsWith("f\t", StringComparison.Ordinal))
            {
                string[] parts = trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 4)
                {
                    continue;
                }

                var faceIndices = new int[parts.Length - 1];
                for (int i = 1; i < parts.Length; i++)
                {
                    faceIndices[i - 1] = ParseObjVertexIndex(parts[i], vertices.Count);
                }

                // Fan-triangulate polygons with 3 or more vertices
                Vector3 v0 = vertices[faceIndices[0]];
                for (int i = 1; i < faceIndices.Length - 1; i++)
                {
                    acc.AddTriangle(v0, vertices[faceIndices[i]], vertices[faceIndices[i + 1]]);
                    if (acc.TriangleCount > MaxTriangleCount)
                    {
                        throw new InvalidDataException("OBJ exceeds maximum allowed triangle count.");
                    }
                }
            }
        }

        if (acc.TriangleCount == 0)
        {
            throw new InvalidDataException("OBJ file contains no valid triangular faces.");
        }

        return acc.Build();
    }

    private static int ParseObjVertexIndex(string token, int vertexCount)
    {
        int slashIdx = token.IndexOf('/');
        string indexPart = slashIdx >= 0 ? token[..slashIdx] : token;
        if (!int.TryParse(indexPart, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rawIndex) || rawIndex == 0)
        {
            throw new InvalidDataException("Invalid face vertex index in OBJ file.");
        }

        int resolved = rawIndex > 0 ? rawIndex - 1 : vertexCount + rawIndex;
        if (resolved < 0 || resolved >= vertexCount)
        {
            throw new InvalidDataException("Face vertex index out of bounds in OBJ file.");
        }

        return resolved;
    }

    private sealed class MetricsAccumulator
    {
        private double _signedVolumeMm3;
        private double _surfaceAreaMm2;
        private float _minX = float.MaxValue;
        private float _minY = float.MaxValue;
        private float _minZ = float.MaxValue;
        private float _maxX = float.MinValue;
        private float _maxY = float.MinValue;
        private float _maxZ = float.MinValue;

        public int TriangleCount { get; private set; }

        public void AddTriangle(Vector3 v0, Vector3 v1, Vector3 v2)
        {
            TriangleCount++;
            UpdateBounds(v0);
            UpdateBounds(v1);
            UpdateBounds(v2);

            _signedVolumeMm3 += Vector3.Dot(v0, Vector3.Cross(v1, v2)) / 6.0;
            _surfaceAreaMm2 += 0.5 * Vector3.Cross(v1 - v0, v2 - v0).Length();
        }

        private void UpdateBounds(Vector3 v)
        {
            if (v.X < _minX) _minX = v.X;
            if (v.Y < _minY) _minY = v.Y;
            if (v.Z < _minZ) _minZ = v.Z;
            if (v.X > _maxX) _maxX = v.X;
            if (v.Y > _maxY) _maxY = v.Y;
            if (v.Z > _maxZ) _maxZ = v.Z;
        }

        public GeometryMetrics Build()
        {
            return new GeometryMetrics
            {
                VolumeCm3 = Math.Round((decimal)(Math.Abs(_signedVolumeMm3) / 1000.0), 4),
                SurfaceAreaCm2 = Math.Round((decimal)(_surfaceAreaMm2 / 100.0), 4),
                DimXMm = Math.Round((decimal)(_maxX - _minX), 4),
                DimYMm = Math.Round((decimal)(_maxY - _minY), 4),
                DimZMm = Math.Round((decimal)(_maxZ - _minZ), 4),
                TriangleCount = TriangleCount
            };
        }
    }
}
