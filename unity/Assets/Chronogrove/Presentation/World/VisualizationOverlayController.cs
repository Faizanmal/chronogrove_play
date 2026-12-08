using Chronogrove.Shared;
using Chronogrove.Simulation;
using UnityEngine;

namespace Chronogrove.Presentation
{
    public enum VisualizationOverlayMode
    {
        None = 0,
        Water = 1,
        Energy = 2,
        Temperature = 3,
        Fire = 4,
        Blight = 5,
        Biodiversity = 6,
        SettlementStability = 7,
        Elevation = 8,
        ConstructionValidity = 9,
        Objectives = 10
    }

    /// <summary>
    /// Independently togglable contextual visualization overlays (never all shown simultaneously).
    /// Distinguishes potential connectivity from actual delivery using color + elevation height cues.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VisualizationOverlayController : MonoBehaviour
    {
        public ChronogroveWorldRenderer worldRenderer;
        public VisualizationOverlayMode activeOverlay = VisualizationOverlayMode.None;

        private static readonly int BASE_COLOR_ID = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock _mpb;

        public void SetOverlay(VisualizationOverlayMode mode, TileState[] states, PuzzleDefinition puzzle = null)
        {
            activeOverlay = mode;
            if (worldRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            // ConstructionValidity shows Void tiles subtly so players can inspect SkyBridge opportunities
            if (mode == VisualizationOverlayMode.ConstructionValidity)
            {
                worldRenderer.SetVoidTilesVisible(true);
            }
            else if (mode == VisualizationOverlayMode.None)
            {
                worldRenderer.SetVoidTilesVisible(false);
            }

            var tiles = worldRenderer.Tiles;
            for (int i = 0; i < tiles.Count; i++)
            {
                TileViewHandle h = tiles[i];
                if (h.overlayMarker == null || h.overlayRenderer == null) continue;

                if (mode == VisualizationOverlayMode.None || states == null || i >= states.Length)
                {
                    h.overlayMarker.SetActive(false);
                    continue;
                }

                TileState s = states[i];
                bool show = EvaluateTileOverlay(mode, s, puzzle, i, out Color col, out float heightScale);
                h.overlayMarker.SetActive(show);
                if (show)
                {
                    if (worldRenderer.catalog?.validPreviewMaterial != null)
                    {
                        h.overlayRenderer.sharedMaterial = worldRenderer.catalog.validPreviewMaterial;
                    }
                    h.overlayMarker.transform.localScale = new Vector3(1.16f, 0.015f * heightScale, 1.16f);
                    h.overlayRenderer.GetPropertyBlock(_mpb);
                    _mpb.SetColor(BASE_COLOR_ID, col);
                    h.overlayRenderer.SetPropertyBlock(_mpb);
                }
            }
        }

        private static bool EvaluateTileOverlay(
            VisualizationOverlayMode mode,
            TileState s,
            PuzzleDefinition puzzle,
            int tileIndex,
            out Color color,
            out float heightScale)
        {
            color = Color.clear;
            heightScale = 1f;

            switch (mode)
            {
                case VisualizationOverlayMode.Water:
                    if (s.Biome == BiomeType.Void) return false;
                    if (s.Water > 50)
                    {
                        color = new Color(0.18f, 0.77f, 0.84f, 0.85f); // Active liquid delivery
                        heightScale = 2.0f;
                        return true;
                    }
                    if (s.Moisture > 250)
                    {
                        color = new Color(0.45f, 0.72f, 0.78f, 0.45f); // Moist but no surface flow
                        return true;
                    }
                    return false;

                case VisualizationOverlayMode.Energy:
                    bool conducts = StructureCatalog.TryGetPlayerPlaceable((int)s.StructureType, out var sdef) && sdef.ConductsEnergy;
                    if (!conducts && s.AllocatedEnergy <= 0 && s.GeneratedEnergy <= 0) return false;
                    if (s.AllocatedEnergy > 0 || s.GeneratedEnergy > 0)
                    {
                        color = new Color(0.99f, 0.76f, 0.20f, 0.90f); // Actually powered!
                        heightScale = 2.5f;
                    }
                    else
                    {
                        color = new Color(0.48f, 0.52f, 0.58f, 0.65f); // Connected/conductive but unpowered!
                        heightScale = 1.0f;
                    }
                    return true;

                case VisualizationOverlayMode.Temperature:
                    if (s.Biome == BiomeType.Void) return false;
                    color = s.Temperature < 0
                        ? new Color(0.55f, 0.82f, 0.98f, 0.75f)
                        : (s.Temperature > 320 ? new Color(0.98f, 0.42f, 0.18f, 0.75f) : new Color(0.50f, 0.80f, 0.52f, 0.45f));
                    return true;

                case VisualizationOverlayMode.Fire:
                    if (s.Fire > 0) { color = new Color(1.0f, 0.34f, 0.14f, 0.95f); heightScale = 3.0f; return true; }
                    if (s.Biome == BiomeType.Forest || s.Biome == BiomeType.LushMeadow) { color = new Color(0.96f, 0.72f, 0.25f, 0.40f); return true; }
                    return false;

                case VisualizationOverlayMode.Blight:
                    if (s.Blight <= 0) return false;
                    color = new Color(0.58f, 0.16f, 0.68f, 0.85f);
                    heightScale = 1f + s.Blight / 500f;
                    return true;

                case VisualizationOverlayMode.Biodiversity:
                    if (s.Biodiversity <= 0) return false;
                    color = new Color(0.42f, 0.78f, 0.32f, 0.75f);
                    heightScale = 1f + s.Biodiversity / 500f;
                    return true;

                case VisualizationOverlayMode.SettlementStability:
                    if (s.StructureType != StructureType.Settlement) return false;
                    color = s.Stability <= 0 ? new Color(0.85f, 0.20f, 0.22f, 0.95f)
                        : (s.Stability >= 700 ? new Color(0.24f, 0.84f, 0.56f, 0.90f) : new Color(0.96f, 0.65f, 0.18f, 0.90f));
                    heightScale = 3.0f;
                    return true;

                case VisualizationOverlayMode.Elevation:
                    if (s.Biome == BiomeType.Void) return false;
                    float t = Mathf.Clamp01((s.Elevation - 1) / 4f);
                    color = Color.Lerp(new Color(0.32f, 0.52f, 0.72f, 0.7f), new Color(0.96f, 0.86f, 0.54f, 0.8f), t);
                    heightScale = 1f + t * 1.5f;
                    return true;

                case VisualizationOverlayMode.ConstructionValidity:
                    bool buildable = s.Biome != BiomeType.Void && s.StructureType == StructureType.None;
                    color = buildable ? new Color(0.24f, 0.84f, 0.66f, 0.60f) : new Color(0.82f, 0.30f, 0.32f, 0.45f);
                    return true;

                case VisualizationOverlayMode.Objectives:
                    if (puzzle?.objectives == null) return false;
                    for (int i = 0; i < puzzle.objectives.Length; i++)
                    {
                        if (puzzle.objectives[i].targetTileIndex == tileIndex)
                        {
                            color = new Color(0.36f, 0.88f, 0.85f, 0.95f);
                            heightScale = 3.2f;
                            return true;
                        }
                    }
                    return false;

                default:
                    return false;
            }
        }
    }
}
