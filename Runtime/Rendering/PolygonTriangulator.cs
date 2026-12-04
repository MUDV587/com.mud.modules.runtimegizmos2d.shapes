using System.Collections.Generic;
using Unity.Mathematics;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    /// <summary>
    /// Simple ear-clipping triangulator for non-self-intersecting simple polygons (v1).
    /// Returns triangle indices relative to the provided vertex list.
    /// </summary>
    internal static class PolygonTriangulator
    {
        public static void Triangulate(IReadOnlyList<float2> vertices, int start, int count, List<int> outIndices)
        {
            outIndices.Clear();
            if (count < 3) return;
            if (count == 3)
            {
                outIndices.Add(0); outIndices.Add(1); outIndices.Add(2);
                return;
            }

            // Build index list, skip near-duplicate consecutive vertices.
            var indices = UnityEngine.Pool.ListPool<int>.Get();
            if (indices.Capacity < count) indices.Capacity = count;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    int prev = (i - 1 + count) % count;
                    if (math.distancesq(vertices[start + i], vertices[start + prev]) > 1e-12f)
                        indices.Add(i);
                }
                if (indices.Count < 3) return;

                float area = SignedArea(vertices, start, indices);
                if (math.abs(area) < 1e-12f)
                {
                    Fan(indices, outIndices);
                    return;
                }
                bool ccw = area > 0f;

                int guard = 0;
                int i0 = 0;
                while (indices.Count > 3 && guard < 4096)
                {
                    guard++;
                    int n = indices.Count;
                    int prevI = (i0 - 1 + n) % n;
                    int nextI = (i0 + 1) % n;
                    int a = indices[prevI];
                    int b = indices[i0];
                    int c = indices[nextI];

                    if (IsEar(vertices, start, indices, prevI, i0, nextI, ccw))
                    {
                        outIndices.Add(a);
                        outIndices.Add(b);
                        outIndices.Add(c);
                        indices.RemoveAt(i0);
                        if (i0 >= indices.Count) i0 = 0;
                    }
                    else
                    {
                        i0++;
                        if (i0 >= indices.Count)
                        {
                            // Full pass with no ear found - fallback.
                            if (guard > indices.Count * 2) break;
                            i0 = 0;
                        }
                    }
                }

                if (indices.Count == 3)
                {
                    outIndices.Add(indices[0]);
                    outIndices.Add(indices[1]);
                    outIndices.Add(indices[2]);
                }
                else if (indices.Count > 3)
                {
                    // Fallback fan for degenerate/self-intersecting cases.
                    Fan(indices, outIndices);
                }
            }
            finally
            {
                UnityEngine.Pool.ListPool<int>.Release(indices);
            }
        }

        static float SignedArea(IReadOnlyList<float2> v, int start, List<int> indices)
        {
            float sum = 0f;
            for (int i = 0; i < indices.Count; i++)
            {
                float2 a = v[start + indices[i]];
                float2 b = v[start + indices[(i + 1) % indices.Count]];
                sum += (a.x * b.y - b.x * a.y);
            }
            return sum * 0.5f;
        }

        static bool IsEar(IReadOnlyList<float2> v, int start, List<int> indices, int prevI, int i0, int nextI, bool ccw)
        {
            float2 a = v[start + indices[prevI]];
            float2 b = v[start + indices[i0]];
            float2 c = v[start + indices[nextI]];
            float cross = Cross(a, b, c);
            if (ccw ? cross <= 1e-12f : cross >= -1e-12f) return false; // reflex or collinear

            for (int j = 0; j < indices.Count; j++)
            {
                if (j == prevI || j == i0 || j == nextI) continue;
                float2 p = v[start + indices[j]];
                if (PointInTriangle(p, a, b, c)) return false;
            }
            return true;
        }

        static float Cross(float2 a, float2 b, float2 c)
        {
            return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        }

        static bool PointInTriangle(float2 p, float2 a, float2 b, float2 c)
        {
            float c1 = Cross(a, b, p);
            float c2 = Cross(b, c, p);
            float c3 = Cross(c, a, p);
            bool hasNeg = (c1 < -1e-12f) || (c2 < -1e-12f) || (c3 < -1e-12f);
            bool hasPos = (c1 > 1e-12f) || (c2 > 1e-12f) || (c3 > 1e-12f);
            return !(hasNeg && hasPos);
        }

        static void Fan(List<int> indices, List<int> outIndices)
        {
            for (int i = 1; i < indices.Count - 1; i++)
            {
                outIndices.Add(indices[0]);
                outIndices.Add(indices[i]);
                outIndices.Add(indices[i + 1]);
            }
        }
    }
}
