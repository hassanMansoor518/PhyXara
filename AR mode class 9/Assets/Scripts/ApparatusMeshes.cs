using System.Collections.Generic;
using UnityEngine;

// Smooth procedural meshes shared by the Class 9 and Class 10 apparatus builders.
// Sizes are in the caller's units (millimetres). Meshes are cached so repeated parts share one asset.
public static class ApparatusMeshes
{
    static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    public static void ClearCache() => cache.Clear();

    static Mesh Cached(string key, System.Func<Mesh> build)
    {
        if (cache.TryGetValue(key, out var mesh) && mesh) return mesh;
        mesh = build();
        mesh.name = key;
        cache[key] = mesh;
        return mesh;
    }

    static string K(float v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);

    /// Box with rounded edges and corners (a rounded cube with smooth normals and box-projected UVs).
    public static Mesh RoundedBox(Vector3 size, float radius, int bevelSegments = 3)
    {
        radius = Mathf.Clamp(radius, 0, Mathf.Min(size.x, size.y, size.z) * .5f - .0001f);
        return Cached($"Rounded box {K(size.x)}x{K(size.y)}x{K(size.z)} r{K(radius)}", () =>
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            var half = size * .5f;
            var inner = half - Vector3.one * radius;
            int seg = Mathf.Max(1, bevelSegments);
            // Each face is a grid whose outer rows sit inside the rounded band; points are pushed onto the shell.
            var axes = new[]
            {
                (Vector3.right, Vector3.forward, Vector3.up), (Vector3.left, Vector3.back, Vector3.up),
                (Vector3.up, Vector3.right, Vector3.forward), (Vector3.down, Vector3.right, Vector3.back),
                (Vector3.forward, Vector3.left, Vector3.up), (Vector3.back, Vector3.right, Vector3.up)
            };
            foreach (var (normal, u, v) in axes)
            {
                // Texture U runs along the face's long edge: wood grain and brushing follow the length of the part.
                var (uDir, vDir) = Mathf.Abs(Vector3.Dot(half, v)) > Mathf.Abs(Vector3.Dot(half, u)) ? (v, u) : (u, v);
                var us = Stops(Mathf.Abs(Vector3.Dot(half, u)), Mathf.Abs(Vector3.Dot(inner, u)));
                var vs = Stops(Mathf.Abs(Vector3.Dot(half, v)), Mathf.Abs(Vector3.Dot(inner, v)));
                float depth = Mathf.Abs(Vector3.Dot(half, normal));
                int start = vertices.Count, grid = us.Count;
                foreach (float b in vs)
                    foreach (float a in us)
                    {
                        var p = normal * depth + u * a + v * b;
                        var core = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        var dir = p - core;
                        var nrm = dir.sqrMagnitude > 1e-12f ? dir.normalized : normal;
                        var point = core + nrm * radius;
                        vertices.Add(point);
                        normals.Add(nrm);
                        uv.Add(new Vector2(Vector3.Dot(point, uDir), Vector3.Dot(point, vDir)) * .01f);
                    }
                for (int j = 0; j < vs.Count - 1; j++)
                    for (int i = 0; i < grid - 1; i++)
                    {
                        int a = start + j * grid + i;
                        triangles.AddRange(new[] { a, a + grid, a + 1, a + 1, a + grid, a + grid + 1 });
                    }
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;

            // Positions along one face axis: the edge, the bevel band (eased towards the corner), then the flat core.
            List<float> Stops(float h, float c)
            {
                var list = new List<float>();
                for (int k = seg; k >= 0; k--) list.Add(-c - (h - c) * Mathf.Sin(k / (float)seg * Mathf.PI / 2));
                for (int k = 0; k <= seg; k++) list.Add(c + (h - c) * Mathf.Sin(k / (float)seg * Mathf.PI / 2));
                return list;
            }
        });
    }

    /// Surface of revolution around +Y. Profile points are (radius, height); sharp corners are kept by duplicating vertices.
    public static Mesh Lathe(string name, Vector2[] profile, int sides = 48, bool closed = false, float smoothAngle = 50)
    {
        var key = new System.Text.StringBuilder("Lathe ").Append(name).Append(' ').Append(sides);
        foreach (var p in profile) key.Append(' ').Append(K(p.x)).Append(',').Append(K(p.y));
        return Cached(key.ToString(), () =>
        {
            // Split the profile at sharp corners so creases stay crisp.
            var rings = new List<(Vector2 point, Vector2 normal, float v)>();
            int count = profile.Length;
            float length = 0;
            for (int i = 0; i < count; i++)
            {
                if (i > 0) length += Vector2.Distance(profile[i - 1], profile[i]);
                bool hasPrev = i > 0 || closed, hasNext = i < count - 1 || closed;
                var prev = profile[(i - 1 + count) % count];
                var next = profile[(i + 1) % count];
                Vector2 inN = hasPrev ? SegNormal(prev, profile[i]) : SegNormal(profile[i], next);
                Vector2 outN = hasNext ? SegNormal(profile[i], next) : inN;
                if (Vector2.Angle(inN, outN) > smoothAngle)
                {
                    rings.Add((profile[i], inN, length));
                    rings.Add((profile[i], outN, length));
                }
                else rings.Add((profile[i], (inN + outN).normalized, length));
            }
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (int r = 0; r < rings.Count; r++)
                for (int s = 0; s <= sides; s++)
                {
                    float a = 2 * Mathf.PI * s / sides;
                    float c = Mathf.Cos(a), sn = Mathf.Sin(a);
                    var (pt, nm, v) = rings[r];
                    vertices.Add(new Vector3(pt.x * c, pt.y, pt.x * sn));
                    normals.Add(new Vector3(nm.x * c, nm.y, nm.x * sn).normalized);
                    uv.Add(new Vector2(v * .01f, s / (float)sides)); // brushing runs along the turned part
                }
            int ringCount = rings.Count;
            for (int r = 0; r < ringCount - 1 + (closed ? 1 : 0); r++)
            {
                int r2 = (r + 1) % ringCount;
                if (rings[r].point == rings[r2].point) continue; // crease duplicate
                for (int s = 0; s < sides; s++)
                {
                    int a = r * (sides + 1) + s, b = r2 * (sides + 1) + s;
                    triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            }
            var mesh = new Mesh();
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        });

        // Outward normal for a profile running bottom-to-top on the outside surface.
        static Vector2 SegNormal(Vector2 a, Vector2 b)
        {
            var d = (b - a).normalized;
            return new Vector2(d.y, -d.x);
        }
    }

    /// A turned part with a wedge cut out of it, like a sectioned teaching model: the profile is swept from
    /// <paramref name="startDegrees"/> through <paramref name="sweepDegrees"/> (angles as in <see cref="Lathe"/>, so 270° faces -Z)
    /// and both cut faces are closed with flat caps showing the wall section. The profile is read as one polygon,
    /// closed along the axis when it starts or ends there.
    public static Mesh LatheCut(string name, Vector2[] profile, float startDegrees, float sweepDegrees, int sides = 48, float smoothAngle = 50)
    {
        var key = new System.Text.StringBuilder("Lathe cut ").Append(name).Append(' ').Append(sides).Append(' ')
            .Append(K(startDegrees)).Append('/').Append(K(sweepDegrees));
        foreach (var p in profile) key.Append(' ').Append(K(p.x)).Append(',').Append(K(p.y));
        return Cached(key.ToString(), () =>
        {
            bool closed = profile[0].x > 1e-4f || profile[profile.Length - 1].x > 1e-4f;
            var rings = new List<(Vector2 point, Vector2 normal, float v)>();
            int count = profile.Length;
            float length = 0;
            for (int i = 0; i < count; i++)
            {
                if (i > 0) length += Vector2.Distance(profile[i - 1], profile[i]);
                bool hasPrev = i > 0 || closed, hasNext = i < count - 1 || closed;
                var prev = profile[(i - 1 + count) % count];
                var next = profile[(i + 1) % count];
                Vector2 inN = hasPrev ? SegNormal(prev, profile[i]) : SegNormal(profile[i], next);
                Vector2 outN = hasNext ? SegNormal(profile[i], next) : inN;
                if (Vector2.Angle(inN, outN) > smoothAngle) { rings.Add((profile[i], inN, length)); rings.Add((profile[i], outN, length)); }
                else rings.Add((profile[i], (inN + outN).normalized, length));
            }
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            float start = startDegrees * Mathf.Deg2Rad, sweep = sweepDegrees * Mathf.Deg2Rad;
            for (int r = 0; r < rings.Count; r++)
                for (int s = 0; s <= sides; s++)
                {
                    float a = start + sweep * s / sides;
                    float c = Mathf.Cos(a), sn = Mathf.Sin(a);
                    var (pt, nm, v) = rings[r];
                    vertices.Add(new Vector3(pt.x * c, pt.y, pt.x * sn));
                    normals.Add(new Vector3(nm.x * c, nm.y, nm.x * sn).normalized);
                    uv.Add(new Vector2(v * .01f, s / (float)sides * sweepDegrees / 360));
                }
            int ringCount = rings.Count;
            for (int r = 0; r < ringCount - 1 + (closed ? 1 : 0); r++)
            {
                int r2 = (r + 1) % ringCount;
                if (rings[r].point == rings[r2].point) continue;
                for (int s = 0; s < sides; s++)
                {
                    int a = r * (sides + 1) + s, b = r2 * (sides + 1) + s;
                    triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            }
            // Flat section faces at both cuts.
            var polygon = CleanPolygon(profile);
            var fan = Triangulate(polygon);
            foreach (float angle in new[] { start, start + sweep })
            {
                float c = Mathf.Cos(angle), sn = Mathf.Sin(angle);
                // The face looks away from the swept material.
                var tangent = new Vector3(-sn, 0, c);
                var normal = angle == start ? -tangent : tangent;
                int first = vertices.Count;
                foreach (var p in polygon)
                {
                    vertices.Add(new Vector3(p.x * c, p.y, p.x * sn));
                    normals.Add(normal);
                    uv.Add(p * .01f);
                }
                for (int i = 0; i < fan.Count; i += 3)
                {
                    int a = first + fan[i], b = first + fan[i + 1], d = first + fan[i + 2];
                    if (Vector3.Dot(Vector3.Cross(vertices[b] - vertices[a], vertices[d] - vertices[a]), normal) < 0) (b, d) = (d, b);
                    triangles.AddRange(new[] { a, b, d });
                }
            }
            var mesh = new Mesh();
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        });

        static Vector2 SegNormal(Vector2 a, Vector2 b)
        {
            var d = (b - a).normalized;
            return new Vector2(d.y, -d.x);
        }
    }

    /// Drops repeated and collinear points so the section polygon can be ear-clipped.
    static List<Vector2> CleanPolygon(Vector2[] points)
    {
        var list = new List<Vector2>();
        foreach (var p in points)
            if (list.Count == 0 || (p - list[list.Count - 1]).sqrMagnitude > 1e-8f) list.Add(p);
        if (list.Count > 1 && (list[0] - list[list.Count - 1]).sqrMagnitude < 1e-8f) list.RemoveAt(list.Count - 1);
        for (bool removed = true; removed && list.Count > 3;)
        {
            removed = false;
            for (int i = 0; i < list.Count; i++)
            {
                var a = list[(i + list.Count - 1) % list.Count]; var b = list[i]; var c = list[(i + 1) % list.Count];
                if (Mathf.Abs(Cross(b - a, c - b)) < 1e-6f) { list.RemoveAt(i); removed = true; break; }
            }
        }
        return list;
    }

    /// Ear-clipping triangulation of a simple polygon; returns index triples into <paramref name="polygon"/>.
    static List<int> Triangulate(List<Vector2> polygon)
    {
        var result = new List<int>();
        var index = new List<int>();
        float area = 0;
        for (int i = 0; i < polygon.Count; i++)
        {
            index.Add(i);
            var p = polygon[i]; var q = polygon[(i + 1) % polygon.Count];
            area += p.x * q.y - q.x * p.y;
        }
        if (area < 0) index.Reverse();
        for (int guard = 0; index.Count > 3 && guard < 10000; guard++)
        {
            bool clipped = false;
            for (int i = 0; i < index.Count && !clipped; i++)
            {
                int a = index[(i + index.Count - 1) % index.Count], b = index[i], c = index[(i + 1) % index.Count];
                if (Cross(polygon[b] - polygon[a], polygon[c] - polygon[b]) <= 1e-7f) continue;
                bool inside = false;
                foreach (int q in index)
                    if (q != a && q != b && q != c && InTriangle(polygon[q], polygon[a], polygon[b], polygon[c])) { inside = true; break; }
                if (inside) continue;
                result.AddRange(new[] { a, b, c });
                index.RemoveAt(i);
                clipped = true;
            }
            if (!clipped) break;
        }
        if (index.Count == 3) result.AddRange(index);
        return result;
    }

    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Cross(b - a, p - a), d2 = Cross(c - b, p - b), d3 = Cross(a - c, p - c);
        return d1 >= 0 && d2 >= 0 && d3 >= 0;
    }

    /// A tube following a polyline with smooth, rounded cross sections. Points are local to the returned mesh.
    public static Mesh Tube(string name, IList<Vector3> path, float radius, int sides = 12, bool capEnds = true)
    {
        var mesh = new Mesh { name = name };
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        Vector3 up = Vector3.up;
        var firstTangent = (path[1] - path[0]).normalized;
        if (Mathf.Abs(Vector3.Dot(firstTangent, up)) > .9f) up = Vector3.right;
        var side = Vector3.Cross(firstTangent, up).normalized;
        float distance = 0;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 tangent = i == 0 ? path[1] - path[0] : i == path.Count - 1 ? path[i] - path[i - 1] : path[i + 1] - path[i - 1];
            tangent.Normalize();
            // Parallel-transport the frame so the tube does not twist.
            side = (side - Vector3.Dot(side, tangent) * tangent).normalized;
            var binormal = Vector3.Cross(tangent, side);
            if (i > 0) distance += Vector3.Distance(path[i - 1], path[i]);
            for (int s = 0; s <= sides; s++)
            {
                float a = 2 * Mathf.PI * s / sides;
                var n = side * Mathf.Cos(a) + binormal * Mathf.Sin(a);
                vertices.Add(path[i] + n * radius);
                normals.Add(n);
                uv.Add(new Vector2(s / (float)sides, distance * .05f));
            }
            if (i == 0) continue;
            int row = (i - 1) * (sides + 1), nextRow = i * (sides + 1);
            for (int s = 0; s < sides; s++)
                triangles.AddRange(new[] { row + s, row + s + 1, nextRow + s, row + s + 1, nextRow + s + 1, nextRow + s });
        }
        if (capEnds)
            foreach (bool end in new[] { false, true })
            {
                int i = end ? path.Count - 1 : 0;
                var tangent = (end ? path[i] - path[i - 1] : path[0] - path[1]).normalized;
                int centre = vertices.Count;
                vertices.Add(path[i]); normals.Add(tangent); uv.Add(Vector2.one * .5f);
                int ring = i * (sides + 1);
                for (int s = 0; s <= sides; s++)
                {
                    vertices.Add(vertices[ring + s]); normals.Add(tangent); uv.Add(Vector2.zero);
                }
                for (int s = 0; s < sides; s++)
                    if (end) triangles.AddRange(new[] { centre, centre + 1 + s, centre + 2 + s });
                    else triangles.AddRange(new[] { centre, centre + 2 + s, centre + 1 + s });
            }
        if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
        mesh.RecalculateTangents(); mesh.RecalculateBounds();
        return mesh;
    }

    /// Catmull-Rom smoothing with an optional sag, for flexible leads and threads.
    public static List<Vector3> SmoothPath(IList<Vector3> points, float cornerRadius, float sag = 0, int perSegment = 6)
    {
        var result = new List<Vector3>();
        // Round each corner with a quadratic fillet, then add gentle gravity sag to long free spans.
        result.Add(points[0]);
        for (int i = 1; i < points.Count - 1; i++)
        {
            var a = points[i - 1]; var b = points[i]; var c = points[i + 1];
            float r = Mathf.Min(cornerRadius, Vector3.Distance(a, b) * .45f, Vector3.Distance(b, c) * .45f);
            var p0 = Vector3.MoveTowards(b, a, r); var p2 = Vector3.MoveTowards(b, c, r);
            AddSpan(result[result.Count - 1], p0);
            for (int s = 1; s <= perSegment; s++)
            {
                float t = s / (float)perSegment;
                result.Add((1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * b + t * t * p2);
            }
        }
        AddSpan(result[result.Count - 1], points[points.Count - 1]);
        return result;

        void AddSpan(Vector3 from, Vector3 to)
        {
            float length = Vector3.Distance(from, to);
            int steps = sag > 0 ? Mathf.Clamp(Mathf.CeilToInt(length / 6), 2, 24) : 1;
            for (int s = 1; s <= steps; s++)
            {
                float t = s / (float)steps;
                var p = Vector3.Lerp(from, to, t);
                // Only near-horizontal spans sag; vertical drops hang straight.
                float horizontal = 1 - Mathf.Abs((to - from).normalized.y);
                p.y -= sag * horizontal * Mathf.Min(1, length / 60) * 4 * t * (1 - t);
                result.Add(p);
            }
        }
    }

    /// Helical coil centred on the Y axis, starting at y = 0 and descending to -height.
    public static Mesh Helix(string name, float coilRadius, float wireRadius, float height, float turns, int perTurn = 24)
    {
        return Cached($"Helix {name} {K(coilRadius)} {K(wireRadius)} {K(height)} {K(turns)}", () =>
        {
            var points = new List<Vector3>();
            int total = Mathf.CeilToInt(turns * perTurn);
            // Straight hook leads at both ends make the coil read as a real spring.
            points.Add(new Vector3(0, wireRadius * 6, 0));
            points.Add(new Vector3(0, 0, 0));
            for (int i = 0; i <= total; i++)
            {
                float t = i / (float)total;
                float a = t * turns * 2 * Mathf.PI;
                points.Add(new Vector3(coilRadius * Mathf.Cos(a), -height * t, coilRadius * Mathf.Sin(a)));
            }
            points.Add(new Vector3(0, -height, 0));
            points.Add(new Vector3(0, -height - wireRadius * 6, 0));
            return Tube(name, points, wireRadius, 10);
        });
    }

    /// Torus lying in the XZ plane.
    public static Mesh Torus(float radius, float thickness, int segments = 48, int sides = 12)
    {
        return Cached($"Torus {K(radius)} {K(thickness)}", () =>
        {
            var profile = new Vector2[sides + 1];
            for (int j = 0; j <= sides; j++)
            {
                float b = 2 * Mathf.PI * j / sides;
                profile[j] = new Vector2(radius + thickness * Mathf.Cos(b), thickness * Mathf.Sin(b));
            }
            return Lathe("Torus", profile, segments, false, 89);
        });
    }

    /// Engraved graduations of a straight scale, merged into one mesh: ticks every <paramref name="step"/> along +X
    /// starting at x = 0, each rising from z = 0 towards +Z and centred on y = 0. Every <paramref name="mediumEvery"/>th
    /// tick is medium length and every <paramref name="longEvery"/>th is long and slightly wider, like a real rule.
    public static Mesh Graduations(float length, float step, Vector3 tickLengths, float width, float thickness,
        int mediumEvery = 5, int longEvery = 10)
    {
        return Cached($"Graduations {K(length)} {K(step)} {K(tickLengths.x)}/{K(tickLengths.y)}/{K(tickLengths.z)} {K(width)} {K(thickness)} {mediumEvery}/{longEvery}", () =>
        {
            var builder = new BoxBuilder();
            int count = Mathf.RoundToInt(length / step);
            for (int i = 0; i <= count; i++)
            {
                bool major = i % longEvery == 0, medium = i % mediumEvery == 0;
                float len = major ? tickLengths.z : medium ? tickLengths.y : tickLengths.x;
                float w = major ? width * 1.45f : medium ? width * 1.15f : width;
                builder.Add(new Vector3(i * step, 0, len * .5f), Quaternion.identity, new Vector3(w, thickness, len));
            }
            return builder.Build();
        });
    }

    /// Graduations of a protractor arc in the XZ plane, merged into one mesh. Degree 0 points along +X and angles turn
    /// about +Y (sign of <paramref name="sweep"/> picks the direction). Ticks run inwards from <paramref name="radius"/>.
    public static Mesh ArcGraduations(float radius, int sweep, int stepDegrees, Vector3 tickLengths, float width, float thickness,
        int mediumEvery = 5, int longEvery = 15)
    {
        return Cached($"Arc graduations {K(radius)} {sweep} {stepDegrees} {K(tickLengths.x)}/{K(tickLengths.y)}/{K(tickLengths.z)} {K(width)} {K(thickness)} {mediumEvery}/{longEvery}", () =>
        {
            var builder = new BoxBuilder();
            float sign = Mathf.Sign(sweep);
            for (int degrees = 0; degrees <= Mathf.Abs(sweep); degrees += stepDegrees)
            {
                bool major = degrees % longEvery == 0, medium = degrees % mediumEvery == 0;
                float len = major ? tickLengths.z : medium ? tickLengths.y : tickLengths.x;
                float w = major ? width * 1.45f : medium ? width * 1.15f : width;
                var turn = Quaternion.AngleAxis(degrees * sign, Vector3.up);
                // Box X runs along the radius, so the tick's long side follows the radial direction.
                builder.Add(turn * Vector3.right * (radius - len * .5f), turn, new Vector3(len, thickness, w));
            }
            return builder.Build();
        });
    }

    /// Accumulates many small flat-shaded boxes into one mesh (used for scale ticks so a ruler is one draw call).
    sealed class BoxBuilder
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> triangles = new List<int>();

        static readonly Vector3[] Faces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        public void Add(Vector3 center, Quaternion rotation, Vector3 size)
        {
            var half = size * .5f;
            foreach (var n in Faces)
            {
                // Two axes spanning the face, ordered so the winding faces outwards.
                var u = n.x != 0 ? Vector3.forward * n.x : n.y != 0 ? Vector3.right : Vector3.right * -n.z;
                var v = Vector3.Cross(n, u);
                int start = vertices.Count;
                for (int k = 0; k < 4; k++)
                {
                    float a = (k == 1 || k == 2) ? 1 : -1, b = k >= 2 ? 1 : -1;
                    var local = Vector3.Scale(n + u * a + v * b, half);
                    vertices.Add(center + rotation * local);
                    normals.Add(rotation * n);
                    uv.Add(new Vector2(a * .5f + .5f, b * .5f + .5f));
                }
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
        }

        public Mesh Build()
        {
            var mesh = new Mesh();
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// Closed cylinder centred on the origin along Y with a small rounded rim (real size, scale 1).
    public static Mesh Cylinder(float diameter, float height, float bevel = -1, int sides = 40)
    {
        float r = diameter * .5f;
        float e = bevel < 0 ? Mathf.Min(r, height * .5f) * .18f : Mathf.Min(bevel, r * .9f, height * .45f);
        var profile = new List<Vector2> { new Vector2(0, -height / 2) };
        for (int i = 0; i <= 3; i++)
        {
            float a = -Mathf.PI / 2 + i * Mathf.PI / 6;
            profile.Add(new Vector2(r - e + e * Mathf.Cos(a), -height / 2 + e + e * Mathf.Sin(a)));
        }
        for (int i = 0; i <= 3; i++)
        {
            float a = i * Mathf.PI / 6;
            profile.Add(new Vector2(r - e + e * Mathf.Cos(a), height / 2 - e + e * Mathf.Sin(a)));
        }
        profile.Add(new Vector2(0, height / 2));
        return Lathe("Cylinder", profile.ToArray(), sides, false, 70);
    }
}
