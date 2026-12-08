using UnityEngine;

namespace Chronogrove.Presentation
{
    /// <summary>
    /// Production orthographic strategy camera with exact 8-corner bounding-box projection fitting
    /// across landscape (16:9), portrait (9:16), and embedded Reddit viewports.
    /// Supports pan, zoom, bounded orbit, touch pinch/drag, focus, and reset.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class IsometricStrategyCamera : MonoBehaviour
    {
        public float defaultYaw = 35f;
        public float defaultPitch = 34f;
        public float minPitch = 24f;
        public float maxPitch = 58f;
        public float cameraDistance = 42f;
        public float framingPadding = 1.18f;
        public float minOrthoSize = 2.4f;
        public float maxOrthoSize = 22.0f;
        public float smoothSpeed = 10f;
        public float panSpeed = 0.015f;
        public float zoomSpeed = 2.5f;

        private Camera _cam;
        private Bounds _framedBounds = new Bounds(Vector3.zero, new Vector3(6f, 3f, 6f));
        private Vector3 _targetFocus;
        private float _targetYaw;
        private float _targetPitch;
        private float _targetOrthoSize = 6f;

        private Vector3 _currentFocus;
        private float _currentYaw;
        private float _currentPitch;
        private float _currentOrthoSize = 6f;
        private float _lastAspect = -1f;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            _targetYaw = _currentYaw = defaultYaw;
            _targetPitch = _currentPitch = defaultPitch;
        }

        /// <summary>
        /// Compute exact orthographic size so all 8 corners of activeBoardBounds fit inside the viewport
        /// at ANY aspect ratio (1280x720, 1920x1080, 720x1280, 1080x1920, Reddit embeds).
        /// </summary>
        public void FrameBounds(Bounds activeBoardBounds, float aspectOverride = -1f, bool immediate = true)
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            _framedBounds = activeBoardBounds;
            _targetFocus = activeBoardBounds.center;
            _targetYaw = defaultYaw;
            _targetPitch = Mathf.Clamp(defaultPitch, minPitch, maxPitch);

            float aspect = aspectOverride > 0.01f ? aspectOverride : (_cam.aspect > 0.01f ? _cam.aspect : 1.777f);
            _lastAspect = aspect;
            _targetOrthoSize = ComputeExactOrthoSize(activeBoardBounds, _targetYaw, _targetPitch, aspect, framingPadding);

            if (immediate)
            {
                _currentFocus = _targetFocus;
                _currentYaw = _targetYaw;
                _currentPitch = _targetPitch;
                _currentOrthoSize = _targetOrthoSize;
                ApplyTransform();
            }
        }

        public float ComputeExactOrthoSize(Bounds bounds, float yawDeg, float pitchDeg, float aspect, float padding)
        {
            Quaternion rot = Quaternion.Euler(pitchDeg, yawDeg, 0f);
            Vector3 right = rot * Vector3.right;
            Vector3 up = rot * Vector3.up;

            Vector3 ext = bounds.extents;
            float maxX = 0f;
            float maxY = 0f;

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 corner = new Vector3(ext.x * sx, ext.y * sy, ext.z * sz);
                        float px = Mathf.Abs(Vector3.Dot(corner, right));
                        float py = Mathf.Abs(Vector3.Dot(corner, up));
                        if (px > maxX) maxX = px;
                        if (py > maxY) maxY = py;
                    }
                }
            }

            float safeAspect = Mathf.Max(0.25f, aspect);
            float neededHalfH = Mathf.Max(maxY, maxX / safeAspect) * padding;
            return Mathf.Clamp(neededHalfH, minOrthoSize, maxOrthoSize);
        }

        public void FocusPoint(Vector3 worldPoint, float orthoSize = 4.2f)
        {
            _targetFocus = worldPoint;
            _targetOrthoSize = Mathf.Clamp(orthoSize, minOrthoSize, maxOrthoSize);
        }

        public void ResetView(bool immediate = false)
        {
            FrameBounds(_framedBounds, -1f, immediate);
        }

        public void PanByScreenDelta(Vector2 screenDelta)
        {
            Quaternion rot = Quaternion.Euler(0f, _currentYaw, 0f);
            Vector3 right = rot * Vector3.right;
            Vector3 forward = rot * Vector3.forward;
            float scale = _currentOrthoSize * panSpeed;
            _targetFocus -= (right * screenDelta.x + forward * screenDelta.y) * scale;
        }

        public void OrbitBy(float deltaYaw, float deltaPitch)
        {
            _targetYaw = (_targetYaw + deltaYaw) % 360f;
            _targetPitch = Mathf.Clamp(_targetPitch + deltaPitch, minPitch, maxPitch);
        }

        public void ZoomBy(float delta)
        {
            _targetOrthoSize = Mathf.Clamp(_targetOrthoSize - delta * zoomSpeed, minOrthoSize, maxOrthoSize);
        }

        /// <summary>
        /// Verifies all 8 corners of activeBoardBounds project within [0, 1] normalized viewport coordinates.
        /// </summary>
        public bool IsBoundsFullyInsideViewport(Bounds bounds)
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            Vector3 c = bounds.center;
            Vector3 e = bounds.extents;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 vp = _cam.WorldToViewportPoint(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
                        if (vp.z <= 0f || vp.x < -0.01f || vp.x > 1.01f || vp.y < -0.01f || vp.y > 1.01f)
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        private void Update()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            if (Mathf.Abs(_cam.aspect - _lastAspect) > 0.02f && _framedBounds.size.sqrMagnitude > 0.1f)
            {
                FrameBounds(_framedBounds, _cam.aspect, immediate: false);
            }

            float dt = Mathf.Clamp01(Time.deltaTime * smoothSpeed);
            _currentFocus = Vector3.Lerp(_currentFocus, _targetFocus, dt);
            _currentYaw = Mathf.LerpAngle(_currentYaw, _targetYaw, dt);
            _currentPitch = Mathf.Lerp(_currentPitch, _targetPitch, dt);
            _currentOrthoSize = Mathf.Lerp(_currentOrthoSize, _targetOrthoSize, dt);
            ApplyTransform();
        }

        public void ApplyTransform()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            _cam.orthographicSize = _currentOrthoSize;
            Quaternion rot = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            transform.position = _currentFocus - rot * Vector3.forward * cameraDistance;
            transform.rotation = rot;
        }
    }
}
