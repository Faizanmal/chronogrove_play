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

    /// <summary>
    /// GPU-instancing-safe environmental state visual driver using MaterialPropertyBlock.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TileVisualStateDriver : MonoBehaviour
    {
        private static readonly int WETNESS_ID = Shader.PropertyToID("_Wetness");
        private static readonly int FROST_ID = Shader.PropertyToID("_Frost");
        private static readonly int SCORCH_ID = Shader.PropertyToID("_Scorch");
        private static readonly int BLIGHT_ID = Shader.PropertyToID("_Blight");
        private static readonly int DISABLED_ID = Shader.PropertyToID("_DisabledAmount");

        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;

        private void EnsureInit()
        {
            if (_renderers == null) _renderers = GetComponentsInChildren<Renderer>(true);
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
        }

        public void ApplyVisualState(float wetness, float frost, float scorch, float blight, float disabled)
        {
            EnsureInit();
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetFloat(WETNESS_ID, Mathf.Clamp01(wetness));
                _mpb.SetFloat(FROST_ID, Mathf.Clamp01(frost));
                _mpb.SetFloat(SCORCH_ID, Mathf.Clamp01(scorch));
                _mpb.SetFloat(BLIGHT_ID, Mathf.Clamp01(blight));
                _mpb.SetFloat(DISABLED_ID, Mathf.Clamp01(disabled));
                r.SetPropertyBlock(_mpb);
            }
        }
    }

    /// <summary>
    /// Drives distinct visual appearance for Disconnected, ConnectedUnpowered, Brownout, and FullyPowered conduits.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnergyConduitVisual : MonoBehaviour
    {
        private static readonly int POWER_RATIO_ID = Shader.PropertyToID("_PowerRatio");
        private static readonly int BROWNOUT_ID = Shader.PropertyToID("_IsBrownout");
        private static readonly int REDUCED_MOTION_ID = Shader.PropertyToID("_ReducedMotion");

        [SerializeField] private EnergyVisualState _state = EnergyVisualState.FullyPowered;
        [SerializeField] private bool _reducedMotion;

        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;

        public void SetState(EnergyVisualState state, bool reducedMotion = false)
        {
            _state = state;
            _reducedMotion = reducedMotion;
            Apply();
        }

        private void OnEnable() => Apply();

        public void Apply()
        {
            if (_renderers == null) _renderers = GetComponentsInChildren<Renderer>(true);
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            float ratio = _state switch
            {
                EnergyVisualState.Disconnected => 0f,
                EnergyVisualState.ConnectedUnpowered => 0.08f,
                EnergyVisualState.Brownout => 0.65f,
                EnergyVisualState.FullyPowered => 1.0f,
                _ => 0f
            };
            float brownout = _state == EnergyVisualState.Brownout ? 1f : 0f;

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null) continue;
                r.enabled = _state != EnergyVisualState.Disconnected;
                r.GetPropertyBlock(_mpb);
                _mpb.SetFloat(POWER_RATIO_ID, ratio);
                _mpb.SetFloat(BROWNOUT_ID, brownout);
                _mpb.SetFloat(REDUCED_MOTION_ID, _reducedMotion ? 1f : 0f);
                r.SetPropertyBlock(_mpb);
            }
        }
    }

    /// <summary>
    /// Lightweight procedural rotor animation for Waterwheel (wheel_rotor) and WindTurbine (blade_rotor).
    /// Respects disabled state and reduced-motion accessibility.
    /// </summary>
    public sealed class StructureRotorAnimator : MonoBehaviour
    {
        public Transform rotorTransform;
        public Vector3 localSpinAxis = Vector3.forward;
        public float degreesPerSecond = 90f;
        public bool isActive = true;
        public bool reducedMotion = false;

        private void Update()
        {
            if (!isActive || reducedMotion || rotorTransform == null) return;
            rotorTransform.Rotate(localSpinAxis, degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
