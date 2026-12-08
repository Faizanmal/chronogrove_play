using System;
using UnityEngine;

namespace Chronogrove.Presentation
{
    [Serializable]
    public sealed class GalleryCameraPreset
    {
        public string label;
        public Vector3 target;
        public float orthoSize = 6.5f;
        public float yawDegrees = 35f;
        public float pitchDegrees = 34f;
    }

    /// <summary>
    /// Dedicated orthographic isometric camera controller for ChronogroveArtGallery.unity.
    /// Distinct from Phase 07 gameplay UI; supports preset navigation, pan, zoom, orbit, and reset.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GalleryCameraController : MonoBehaviour
    {
        public GalleryCameraPreset[] presets = Array.Empty<GalleryCameraPreset>();
        public int activePresetIndex;
        public float distance = 32f;
        public float minOrthoSize = 2.2f;
        public float maxOrthoSize = 18.0f;
        public bool showcaseOrbitEnabled;
        public float showcaseOrbitSpeed = 8f;

        private Camera _cam;
        private Vector3 _currentTarget;
        private float _currentYaw = 35f;
        private float _currentPitch = 34f;
        private float _currentOrtho = 6.5f;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam != null)
            {
                _cam.orthographic = true;
            }
            if (presets != null && presets.Length > 0)
            {
                ApplyPreset(Mathf.Clamp(activePresetIndex, 0, presets.Length - 1));
            }
        }

        public void ApplyPreset(int index)
        {
            if (presets == null || index < 0 || index >= presets.Length) return;
            activePresetIndex = index;
            GalleryCameraPreset p = presets[index];
            _currentTarget = p.target;
            _currentYaw = p.yawDegrees;
            _currentPitch = p.pitchDegrees;
            _currentOrtho = Mathf.Clamp(p.orthoSize, minOrthoSize, maxOrthoSize);
            UpdateCameraTransform();
        }

        public void FrameTarget(Vector3 target, float orthoSize, float yawDeg = 35f, float pitchDeg = 34f)
        {
            _currentTarget = target;
            _currentOrtho = Mathf.Clamp(orthoSize, minOrthoSize, maxOrthoSize);
            _currentYaw = yawDeg;
            _currentPitch = pitchDeg;
            UpdateCameraTransform();
        }

        private void Update()
        {
            if (showcaseOrbitEnabled)
            {
                _currentYaw = (_currentYaw + showcaseOrbitSpeed * Time.deltaTime) % 360f;
                UpdateCameraTransform();
            }
        }

        public void UpdateCameraTransform()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam != null)
            {
                _cam.orthographic = true;
                // Keep vertical framing readable across both desktop (16:9) and mobile portrait (9:16)
                float aspect = _cam.aspect > 0.01f ? _cam.aspect : 1.777f;
                float portraitCompensation = aspect < 1.0f ? Mathf.Clamp(1.0f / aspect * 0.72f, 1.0f, 1.65f) : 1.0f;
                _cam.orthographicSize = _currentOrtho * portraitCompensation;
            }
            Quaternion rot = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            transform.position = _currentTarget - rot * Vector3.forward * distance;
            transform.rotation = rot;
        }
    }
}
