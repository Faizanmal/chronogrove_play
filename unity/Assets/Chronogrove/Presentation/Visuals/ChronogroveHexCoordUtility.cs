using Chronogrove.Simulation;
using UnityEngine;

namespace Chronogrove.Presentation
{
    public static class ChronogroveHexCoordUtility
    {
        public const float HEX_OUTER_RADIUS = 1.0f;
        public const float HEX_INNER_RADIUS = 0.8660254f;
        public const float ELEVATION_STEP = 0.35f;

        /// <summary>
        /// Canonical pointy-top axial (q, r) to Unity world position (Y-up, +X East, +Z North).
        /// Matches tools/art_pipeline/generators/mesh_builder.py and HexGrid.cs exactly.
        /// </summary>
        public static Vector3 AxialToWorld(int q, int r, int elevation)
        {
            float x = HEX_OUTER_RADIUS * 1.7320508f * (q + r * 0.5f);
            float z = -HEX_OUTER_RADIUS * 1.5f * r;
            float y = elevation * ELEVATION_STEP;
            return new Vector3(x, y, z);
        }

        public static Quaternion RotationForDirection(HexDirection dir)
        {
            return Quaternion.Euler(0f, ((int)dir) * 60f, 0f);
        }
    }
}
