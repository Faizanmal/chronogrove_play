using UnityEngine;

namespace Chronogrove.Presentation
{
    /// <summary>
    /// GPU-instancing-safe environmental state visual driver using MaterialPropertyBlock.
    /// Filename matches class name identically to guarantee valid Unity MonoScript serialization.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TileVisualStateDriver : MonoBehaviour
    {
        private static readonly int WETNESS_ID = Shader.PropertyToID("_Wetness");
        private static readonly int FROST_ID = Shader.PropertyToID("_Frost");
        private static readonly int SCORCH_ID = Shader.PropertyToID("_Scorch");
        private static readonly int BLIGHT_ID = Shader.PropertyToID("_Blight");
        private static readonly int DISABLED_ID = Shader.PropertyToID("_DisabledAmount");

        [SerializeField, Range(0f, 1f)] private float _wetness;
        [SerializeField, Range(0f, 1f)] private float _frost;
        [SerializeField, Range(0f, 1f)] private float _scorch;
        [SerializeField, Range(0f, 1f)] private float _blight;
        [SerializeField, Range(0f, 1f)] private float _disabledAmount;

        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;

        private void OnEnable()
        {
            ApplyVisualState(_wetness, _frost, _scorch, _blight, _disabledAmount);
        }

        private void EnsureInit()
        {
            if (_renderers == null || _renderers.Length == 0)
                _renderers = GetComponentsInChildren<Renderer>(true);
            if (_mpb == null)
                _mpb = new MaterialPropertyBlock();
        }

        public void ApplyVisualState(float wetness, float frost, float scorch, float blight, float disabled)
        {
            _wetness = Mathf.Clamp01(wetness);
            _frost = Mathf.Clamp01(frost);
            _scorch = Mathf.Clamp01(scorch);
            _blight = Mathf.Clamp01(blight);
            _disabledAmount = Mathf.Clamp01(disabled);

            EnsureInit();
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetFloat(WETNESS_ID, _wetness);
                _mpb.SetFloat(FROST_ID, _frost);
                _mpb.SetFloat(SCORCH_ID, _scorch);
                _mpb.SetFloat(BLIGHT_ID, _blight);
                _mpb.SetFloat(DISABLED_ID, _disabledAmount);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
