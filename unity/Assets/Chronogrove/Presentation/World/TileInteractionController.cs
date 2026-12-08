using System;
using Chronogrove.Shared;
using Chronogrove.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Chronogrove.Presentation
{
    /// <summary>
    /// Authoritative raycast tile selection, hover/selected highlight, 6-direction structure preview,
    /// contextual Void visibility (shown only for SkyBridge), and pointer-over-UI protection.
    /// Uses ActionApplier.ValidateAction directly — zero duplicated placement rules!
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TileInteractionController : MonoBehaviour
    {
        public ChronogroveWorldRenderer worldRenderer;
        public Camera interactionCamera;

        public StructureType selectedTool = StructureType.None;
        public int selectedRotation;

        public int HoveredTileIndex { get; private set; } = -1;
        public int SelectedTileIndex { get; private set; } = -1;
        public bool LastPreviewValid { get; private set; }
        public ActionErrorCode LastPreviewError { get; private set; } = default;

        public event Action<int> OnTileSelected;
        public event Action<int, bool, ActionErrorCode> OnPlacementPreviewUpdated;

        private PlanningState _planningState;
        private GameObject _hoverRing;
        private GameObject _selectedRing;
        private GameObject _previewGhost;
        private StructureType _previewGhostType = StructureType.None;

        public void BindPlanningState(PlanningState planningState)
        {
            _planningState = planningState;
            EnsureHighlightRings();
            RefreshPreview();
        }

        public void SelectTool(StructureType tool, int rotation = 0)
        {
            selectedTool = tool;
            selectedRotation = ((rotation % 6) + 6) % 6;
            if (worldRenderer != null)
            {
                // Void tiles remain hidden unless SkyBridge is selected!
                worldRenderer.SetVoidTilesVisible(tool == StructureType.SkyBridge);
            }
            RebuildPreviewGhost();
            RefreshPreview();
        }

        public void RotateToolClockwise()
        {
            selectedRotation = (selectedRotation + 1) % 6;
            RefreshPreview();
        }

        public bool TrySelectTileAtRay(Ray ray)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return false;

            if (Physics.Raycast(ray, out RaycastHit hit, 200f))
            {
                var handle = hit.collider.GetComponentInParent<TileViewHandle>();
                if (handle != null)
                {
                    if (handle.isVoid && selectedTool != StructureType.SkyBridge)
                        return false;

                    SelectTile(handle.tileIndex);
                    return true;
                }
            }
            return false;
        }

        public void HoverTile(int tileIndex)
        {
            HoveredTileIndex = tileIndex;
            EnsureHighlightRings();
            if (worldRenderer == null || tileIndex < 0 || tileIndex >= worldRenderer.Tiles.Count)
            {
                if (_hoverRing != null) _hoverRing.SetActive(false);
                if (_previewGhost != null) _previewGhost.SetActive(false);
                return;
            }

            TileViewHandle h = worldRenderer.Tiles[tileIndex];
            if (_hoverRing != null)
            {
                _hoverRing.SetActive(true);
                _hoverRing.transform.position = h.TopWorldPosition + new Vector3(0f, 0.04f, 0f);
            }
            RefreshPreview();
        }

        public void SelectTile(int tileIndex)
        {
            SelectedTileIndex = tileIndex;
            EnsureHighlightRings();
            if (worldRenderer != null && tileIndex >= 0 && tileIndex < worldRenderer.Tiles.Count)
            {
                TileViewHandle h = worldRenderer.Tiles[tileIndex];
                if (_selectedRing != null)
                {
                    _selectedRing.SetActive(true);
                    _selectedRing.transform.position = h.TopWorldPosition + new Vector3(0f, 0.05f, 0f);
                }
            }
            else if (_selectedRing != null)
            {
                _selectedRing.SetActive(false);
            }
            OnTileSelected?.Invoke(tileIndex);
            RefreshPreview();
        }

        public ActionValidationResult EvaluatePlacementAt(int tileIndex)
        {
            if (_planningState == null || selectedTool == StructureType.None || tileIndex < 0)
            {
                return ActionValidationResult.Fail(ActionErrorCode.ERR_INVALID_ACTION_TYPE, -1, "No tool or tile selected.");
            }
            PlayerAction action = PlayerAction.Place(tileIndex, selectedTool, selectedRotation);
            return ActionValidator.ValidateAction(_planningState, action, 0);
        }

        private void RefreshPreview()
        {
            int targetIdx = HoveredTileIndex >= 0 ? HoveredTileIndex : SelectedTileIndex;
            if (selectedTool == StructureType.None || worldRenderer == null || targetIdx < 0 || targetIdx >= worldRenderer.Tiles.Count)
            {
                if (_previewGhost != null) _previewGhost.SetActive(false);
                LastPreviewValid = false;
                return;
            }

            if (_previewGhost == null || _previewGhostType != selectedTool)
            {
                RebuildPreviewGhost();
            }

            ActionValidationResult validation = EvaluatePlacementAt(targetIdx);
            LastPreviewValid = validation.Valid;
            LastPreviewError = validation.ErrorCode;

            if (_previewGhost != null)
            {
                TileViewHandle h = worldRenderer.Tiles[targetIdx];
                _previewGhost.SetActive(true);
                _previewGhost.transform.position = h.TopWorldPosition + new Vector3(0f, 0.03f, 0f);
                _previewGhost.transform.rotation = ChronogroveHexCoordUtility.RotationForDirection((HexDirection)selectedRotation);

                Material mat = validation.Valid
                    ? worldRenderer.catalog.validPreviewMaterial
                    : worldRenderer.catalog.invalidPreviewMaterial;

                if (mat != null)
                {
                    foreach (Renderer r in _previewGhost.GetComponentsInChildren<Renderer>(true))
                    {
                        r.sharedMaterial = mat;
                    }
                }
            }

            OnPlacementPreviewUpdated?.Invoke(targetIdx, LastPreviewValid, LastPreviewError);
        }

        private void RebuildPreviewGhost()
        {
            if (_previewGhost != null)
            {
                if (Application.isPlaying) Destroy(_previewGhost);
                else DestroyImmediate(_previewGhost);
                _previewGhost = null;
            }
            _previewGhostType = selectedTool;
            if (selectedTool == StructureType.None || worldRenderer?.catalog == null) return;

            var entry = worldRenderer.catalog.ResolveStructureEntry(selectedTool, out _);
            if (entry?.prefab == null) return;

            _previewGhost = Instantiate(entry.prefab, transform);
            _previewGhost.name = $"PlacementPreview_{selectedTool}";
            foreach (Collider c in _previewGhost.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
            _previewGhost.SetActive(false);
        }

        private void EnsureHighlightRings()
        {
            if (_hoverRing == null)
            {
                _hoverRing = CreateRing("TileHoverRing", new Color(0.95f, 0.90f, 0.65f, 0.8f), 1.48f);
            }
            if (_selectedRing == null)
            {
                _selectedRing = CreateRing("TileSelectedRing", new Color(0.24f, 0.84f, 0.66f, 0.95f), 1.56f);
            }
        }

        private GameObject CreateRing(string ringName, Color color, float scaleXZ)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = ringName;
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(scaleXZ, 0.014f, scaleXZ);
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (worldRenderer?.catalog?.validPreviewMaterial != null)
            {
                r.sharedMaterial = worldRenderer.catalog.validPreviewMaterial;
            }
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", color);
            r.SetPropertyBlock(mpb);
            go.SetActive(false);
            return go;
        }
    }
}
