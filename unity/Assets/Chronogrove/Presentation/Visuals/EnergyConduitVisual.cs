using UnityEngine;

namespace Chronogrove.Presentation
{
    /// <summary>
    /// Drives distinct visual appearance for Disconnected, ConnectedUnpowered, Brownout, and FullyPowered conduits.
    /// Filename matches class name identically to guarantee valid Unity MonoScript serialization.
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

        public EnergyVisualState State => _state;

        public void SetState(EnergyVisualState state, bool reducedMotion = false)
        {
            _state = state;
            _reducedMotion = reducedMotion;
            Apply();
        }

        private void OnEnable() => Apply();

        public void Apply()
        {
            if (_renderers == null || _renderers.Length == 0)
                _renderers = GetComponentsInChildren<Renderer>(true);
            if (_mpb == null)
                _mpb = new MaterialPropertyBlock();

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
}
