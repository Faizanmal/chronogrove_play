using System;
using System.Collections.Generic;
using Chronogrove.Shared;
using Chronogrove.Simulation;
using UnityEngine;

namespace Chronogrove.Presentation
{
    public sealed class GeneratedIslandComponent
    {
        public int ComponentIndex { get; set; }
        public int[] TileIndices { get; set; } = Array.Empty<int>();
        public Vector3 Centroid { get; set; }
        public Mesh CliffAndUndersideMesh { get; set; }
        public Bounds WorldBounds { get; set; }
    }

    /// <summary>
    /// Generates continuous, watertight, outward-wound procedural floating island cliff & underside meshes
    /// per connected component of active (non-Void) tiles.
    ///
    /// Eliminates redundant internal cliff faces:
    ///   - Exterior boundary edges (adjacent to Void or out-of-bounds) form a unified layered island cliff
    ///     tapering smoothly toward the connected component's underside rock keel.
    ///   - Interior elevation drops (neighbor.elevation < tile.elevation) form clean stepped terrace risers.
    ///   - Same-level or lower interior edges emit zero redundant cliff geometry.
    /// </summary>
    public static class ConnectedIslandMeshGenerator
    {
        // Pointy-top hex corners in CW order from +Y starting at 90 deg (North)
        // Edge d (0..5 = E, SE, SW, W, NW, NE) connects corner[d] -> corner[(d+1)%6]
        private static readonly Vector3[] HEX_CORNERS = BuildHexCorners(ChronogroveHexCoordUtility.HEX_OUTER_RADIUS);

        private static Vector3[] BuildHexCorners(float radius)
        {
            var pts = new Vector3[6];
            for (int i = 0; i < 6; i++)
            {
                // Start at +30 deg so edge d (corner[d] -> corner[(d+1)%6]) faces EXACTLY HexDirection d (0=E, 1=SE, 2=SW, 3=W, 4=NW, 5=NE)!
                float rad = (30f - 60f * i) * Mathf.Deg2Rad;
                pts[i] = new Vector3(radius * Mathf.Cos(rad), 0f, radius * Mathf.Sin(rad));
            }
            return pts;
        }

        // Exact palette atlas UV centers matching tools/art_pipeline/generators/palette.py (8x8 grid)
        private static Vector2 AtlasUV(int col, int row)
        {
            float u = (col + 0.5f) / 8f;
            float v = 1f - (row + 0.5f) / 8f;
            return new Vector2(u, v);
        }

        public static Vector2 BiomeTopUV(BiomeType biome) => biome switch
        {
            BiomeType.Bedrock => AtlasUV(6, 0),
            BiomeType.AridSoil => AtlasUV(0, 1),
            BiomeType.FertileSoil => AtlasUV(2, 1),
            BiomeType.LushMeadow => AtlasUV(0, 2),
            BiomeType.Forest => AtlasUV(2, 2),
            BiomeType.Wetland => AtlasUV(4, 2),
            BiomeType.Scorched => AtlasUV(4, 1),
            BiomeType.Permafrost => AtlasUV(3, 3),
            BiomeType.VolcanicBasalt => AtlasUV(4, 0),
            BiomeType.AncientRuins => AtlasUV(3, 0),
            _ => AtlasUV(0, 0)
        };

        private static Vector2 BiomeStrataUV(BiomeType biome) => biome switch
        {
            BiomeType.AridSoil => AtlasUV(1, 1),
            BiomeType.FertileSoil => AtlasUV(3, 1),
            BiomeType.LushMeadow => AtlasUV(2, 1),
            BiomeType.Forest => AtlasUV(3, 1),
            BiomeType.Wetland => AtlasUV(7, 1),
            BiomeType.Scorched => AtlasUV(4, 0),
            BiomeType.Permafrost => AtlasUV(4, 3),
            BiomeType.VolcanicBasalt => AtlasUV(5, 0),
            BiomeType.AncientRuins => AtlasUV(1, 0),
            _ => AtlasUV(0, 0)
        };

        /// <summary>
        /// Build a flush top-cap hex plate mesh for an individual tile (with soft top bevel, zero underside cone).
        /// </summary>
        public static Mesh BuildTileTopPlateMesh(BiomeType biome)
        {
            var verts = new List<Vector3>(36);
            var uvs = new List<Vector2>(36);
            var tris = new List<int>(54);

            Vector2 topUv = BiomeTopUV(biome);
            Vector2 bevelUv = BiomeStrataUV(biome);

            float rInner = ChronogroveHexCoordUtility.HEX_OUTER_RADIUS - 0.032f;
            float rOuter = ChronogroveHexCoordUtility.HEX_OUTER_RADIUS + 0.002f; // 2mm overlap prevents hairline cracks
            const float bevelDrop = 0.028f;

            Vector3 center = Vector3.zero;
            var inner = BuildHexCorners(rInner);
            var outer = BuildHexCorners(rOuter);
            for (int i = 0; i < 6; i++) outer[i].y = -bevelDrop;

            for (int i = 0; i < 6; i++)
            {
                int ni = (i + 1) % 6;
                // CW from +Y => normal = (0, +1, 0)
                AddTri(verts, uvs, tris, center, inner[i], inner[ni], topUv);
                // Top bevel rim (outward & upward)
                AddQuad(verts, uvs, tris, outer[i], inner[i], inner[ni], outer[ni], bevelUv);
            }

            var mesh = new Mesh { name = $"M_TileTop_{biome}" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Partition active (non-Void) tiles into connected components and generate one continuous
        /// layered cliff + tapered floating-island underside mesh per connected island.
        /// </summary>
        public static List<GeneratedIslandComponent> GenerateConnectedIslands(
            HexGrid grid,
            BiomeType[] biomes,
            int[] elevations,
            int seed)
        {
            int count = grid.CellCount;
            var visited = new bool[count];
            var islands = new List<GeneratedIslandComponent>();

            for (int start = 0; start < count; start++)
            {
                if (visited[start] || biomes[start] == BiomeType.Void) continue;

                var comp = new List<int>();
                var queue = new Queue<int>();
                visited[start] = true;
                queue.Enqueue(start);

                while (queue.Count > 0)
                {
                    int cur = queue.Dequeue();
                    comp.Add(cur);
                    for (int d = 0; d < 6; d++)
                    {
                        int nb = grid.GetNeighborIndex(cur, (HexDirection)d);
                        if (nb >= 0 && !visited[nb] && biomes[nb] != BiomeType.Void)
                        {
                            visited[nb] = true;
                            queue.Enqueue(nb);
                        }
                    }
                }

                comp.Sort();
                islands.Add(BuildIslandComponentMesh(islands.Count, comp.ToArray(), grid, biomes, elevations, seed));
            }

            return islands;
        }

        private static GeneratedIslandComponent BuildIslandComponentMesh(
            int compIdx,
            int[] tileIndices,
            HexGrid grid,
            BiomeType[] biomes,
            int[] elevations,
            int seed)
        {
            var verts = new List<Vector3>(tileIndices.Length * 48);
            var uvs = new List<Vector2>(tileIndices.Length * 48);
            var tris = new List<int>(tileIndices.Length * 72);

            Vector3 centroid = Vector3.zero;
            float minTopY = float.MaxValue;
            var bounds = new Bounds();
            bool hasBounds = false;

            for (int i = 0; i < tileIndices.Length; i++)
            {
                int ti = tileIndices[i];
                HexCoord c = grid.GetCoord(ti);
                Vector3 wp = ChronogroveHexCoordUtility.AxialToWorld(c.Q, c.R, elevations[ti]);
                centroid += wp;
                if (wp.y < minTopY) minTopY = wp.y;

                var tileBounds = new Bounds(wp + new Vector3(0f, -0.5f, 0f), new Vector3(2.0f, 2.2f, 2.0f));
                if (!hasBounds) { bounds = tileBounds; hasBounds = true; }
                else bounds.Encapsulate(tileBounds);
            }
            centroid /= Mathf.Max(1, tileIndices.Length);

            float keelY = minTopY - 2.35f - ((Mathf.Abs(seed + compIdx * 37) % 5) * 0.10f);
            Vector3 keelTip = new Vector3(centroid.x, keelY, centroid.z);

            Vector2 limestoneUv = AtlasUV(0, 0);
            Vector2 warmStoneUv = AtlasUV(1, 0);
            Vector2 shadowStoneUv = AtlasUV(2, 0);
            Vector2 cliffUnderUv = AtlasUV(7, 0);

            for (int i = 0; i < tileIndices.Length; i++)
            {
                int ti = tileIndices[i];
                HexCoord c = grid.GetCoord(ti);
                int elev = elevations[ti];
                Vector3 wp = ChronogroveHexCoordUtility.AxialToWorld(c.Q, c.R, elev);
                Vector2 strataUv = BiomeStrataUV(biomes[ti]);

                for (int d = 0; d < 6; d++)
                {
                    int nb = grid.GetNeighborIndex(ti, (HexDirection)d);
                    bool isExterior = nb < 0 || biomes[nb] == BiomeType.Void;

                    Vector3 c0 = wp + HEX_CORNERS[d];
                    Vector3 c1 = wp + HEX_CORNERS[(d + 1) % 6];
                    // Slight vertical offset so top plate bevel meets cliff seamlessly
                    Vector3 top0 = new Vector3(c0.x, wp.y - 0.025f, c0.z);
                    Vector3 top1 = new Vector3(c1.x, wp.y - 0.025f, c1.z);

                    if (!isExterior)
                    {
                        int nbElev = elevations[nb];
                        if (nbElev < elev)
                        {
                            // Exposed interior elevation terrace riser ONLY down to neighbor surface
                            float nbY = nbElev * ChronogroveHexCoordUtility.ELEVATION_STEP - 0.03f;
                            float midY = Mathf.Lerp(top0.y, nbY, 0.35f);
                            Vector3 m0 = new Vector3(top0.x, midY, top0.z);
                            Vector3 m1 = new Vector3(top1.x, midY, top1.z);
                            Vector3 b0 = new Vector3(top0.x, nbY, top0.z);
                            Vector3 b1 = new Vector3(top1.x, nbY, top1.z);
                            AddQuad(verts, uvs, tris, top0, top1, m1, m0, strataUv);
                            AddQuad(verts, uvs, tris, m0, m1, b1, b0, warmStoneUv);
                        }
                        continue;
                    }

                    // Exterior island rim: layered geological cliff tapering smoothly into unified island keel
                    float hVar0 = DeterministicRockOffset(c0.x, c0.z, seed);
                    float hVar1 = DeterministicRockOffset(c1.x, c1.z, seed);

                    float yStrata = wp.y - 0.17f;
                    float yMid = minTopY - 0.82f + hVar0 * 0.14f;
                    float yMid1 = minTopY - 0.82f + hVar1 * 0.14f;
                    float yLow = minTopY - 1.56f + hVar0 * 0.18f;
                    float yLow1 = minTopY - 1.56f + hVar1 * 0.18f;

                    Vector3 s0 = new Vector3(top0.x, yStrata, top0.z);
                    Vector3 s1 = new Vector3(top1.x, yStrata, top1.z);

                    // Taper gently inward toward island centroid so the whole island reads as one sculptural floating landmass!
                    Vector3 mid0 = LerpXZ(s0, centroid, 0.16f, yMid);
                    Vector3 mid1 = LerpXZ(s1, centroid, 0.16f, yMid1);
                    Vector3 low0 = LerpXZ(s0, centroid, 0.48f, yLow);
                    Vector3 low1 = LerpXZ(s1, centroid, 0.48f, yLow1);

                    // Band 1: Soil/turf strata lip (CW from outside: top0 -> top1 -> s1 -> s0)
                    AddQuad(verts, uvs, tris, top0, top1, s1, s0, strataUv);
                    // Band 2: Warm sunlit limestone cliff face
                    AddQuad(verts, uvs, tris, s0, s1, mid1, mid0, limestoneUv);
                    // Band 3: Deeper shaded bedrock taper
                    AddQuad(verts, uvs, tris, mid0, mid1, low1, low0, shadowStoneUv);
                    // Band 4: Convergence into unified floating island underside keel
                    AddTri(verts, uvs, tris, low0, low1, keelTip, cliffUnderUv);
                }
            }

            var mesh = new Mesh { name = $"M_ConnectedIsland_{compIdx}" };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            bounds.Encapsulate(mesh.bounds);

            return new GeneratedIslandComponent
            {
                ComponentIndex = compIdx,
                TileIndices = tileIndices,
                Centroid = centroid,
                CliffAndUndersideMesh = mesh,
                WorldBounds = bounds
            };
        }

        private static Vector3 LerpXZ(Vector3 from, Vector3 center, float t, float y)
        {
            return new Vector3(
                Mathf.Lerp(from.x, center.x, t),
                y,
                Mathf.Lerp(from.z, center.z, t)
            );
        }

        private static float DeterministicRockOffset(float x, float z, int seed)
        {
            float v = Mathf.Sin(x * 1.73f + z * 2.19f + seed * 0.37f) * Mathf.Cos(x * 0.91f - z * 1.41f);
            return Mathf.Clamp(v, -1f, 1f);
        }

        private static void AddTri(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector2 uv)
        {
            int idx = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
        }

        private static void AddQuad(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv)
        {
            AddTri(verts, uvs, tris, a, b, c, uv);
            AddTri(verts, uvs, tris, a, c, d, uv);
        }
    }
}
