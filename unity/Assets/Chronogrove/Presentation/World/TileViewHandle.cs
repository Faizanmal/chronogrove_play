using Chronogrove.Shared;
using UnityEngine;

namespace Chronogrove.Presentation
{
    /// <summary>
    /// Per-tile scene handle storing authoritative coordinates, collider, and visual slots.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TileViewHandle : MonoBehaviour
    {
        public int tileIndex;
        public int q;
        public int r;
        public int elevation;
        public BiomeType currentBiome;
        public StructureType currentStructure;
        public int currentRotation;
        public bool isVoid;

        public MeshFilter topPlateFilter;
        public TileVisualStateDriver visualDriver;
        public GameObject voidVisualRoot;
        public GameObject waterSurfaceObject;
        public Transform structureSlot;
        public Transform vegetationSlot;
        public GameObject overlayMarker;
        public Renderer overlayRenderer;

        public Vector3 TopWorldPosition => transform.position;
    }
}
