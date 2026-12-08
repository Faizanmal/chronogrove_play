using UnityEngine;

namespace Chronogrove.Presentation
{
    /// <summary>
    /// Lightweight atmospheric sky dome, drifting stylized clouds, and distant floating-isle silhouettes.
    /// Respects ReducedMotion and Mobile quality budgets (zero heavy post-processing).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AtmosphereBackdropController : MonoBehaviour
    {
        public bool reducedMotion;
        public float cloudDriftSpeed = 0.22f;
        public Transform cloudsRoot;
        public Renderer skyDomeRenderer;

        private Vector3[] _cloudBasePositions;
        private Transform[] _clouds;

        public void BuildProceduralAtmosphere(Material skyMaterial, Material cloudMaterial, Material distantIsleMaterial)
        {
            // Clear prior children
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Destroy(transform.GetChild(i).gameObject);
                else DestroyImmediate(transform.GetChild(i).gameObject);
            }

            // 1. Sky Gradient Dome
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "SkyGradientDome";
            dome.transform.SetParent(transform, false);
            dome.transform.localScale = Vector3.one * 180f;
            DestroyCollider(dome);
            skyDomeRenderer = dome.GetComponent<Renderer>();
            if (skyMaterial != null) skyDomeRenderer.sharedMaterial = skyMaterial;
            skyDomeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skyDomeRenderer.receiveShadows = false;

            // 2. Stylized Drifting Cloud Clusters
            var cloudsGo = new GameObject("DriftingClouds");
            cloudsGo.transform.SetParent(transform, false);
            cloudsRoot = cloudsGo.transform;

            Vector3[] cloudCenters =
            {
                new Vector3(-18f, -3.2f, 14f),
                new Vector3(16f, -2.8f, 18f),
                new Vector3(-22f, -3.8f, -12f),
                new Vector3(20f, -3.4f, -14f),
                new Vector3(0f, -4.2f, 24f),
                new Vector3(4f, -4.5f, -22f),
            };
            _clouds = new Transform[cloudCenters.Length];
            _cloudBasePositions = new Vector3[cloudCenters.Length];

            for (int i = 0; i < cloudCenters.Length; i++)
            {
                var cluster = new GameObject($"CloudCluster_{i}");
                cluster.transform.SetParent(cloudsRoot, false);
                cluster.transform.localPosition = cloudCenters[i];
                _clouds[i] = cluster.transform;
                _cloudBasePositions[i] = cloudCenters[i];

                // 3 soft flattened puffs per cloud cluster
                Vector3[] offsets = { Vector3.zero, new Vector3(1.6f, -0.15f, 0.5f), new Vector3(-1.5f, -0.2f, -0.4f) };
                Vector3[] scales = { new Vector3(3.6f, 0.95f, 2.2f), new Vector3(2.4f, 0.75f, 1.7f), new Vector3(2.2f, 0.70f, 1.6f) };
                for (int p = 0; p < 3; p++)
                {
                    var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    puff.transform.SetParent(cluster.transform, false);
                    puff.transform.localPosition = offsets[p];
                    puff.transform.localScale = scales[p];
                    DestroyCollider(puff);
                    var r = puff.GetComponent<Renderer>();
                    if (cloudMaterial != null) r.sharedMaterial = cloudMaterial;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }

            // 3. Distant Floating Archipelago Silhouettes for Depth
            var distantRoot = new GameObject("DistantSilhouettes").transform;
            distantRoot.SetParent(transform, false);
            Vector3[] spirePos =
            {
                new Vector3(-30f, -5.5f, 26f),
                new Vector3(28f, -4.8f, 28f),
                new Vector3(34f, -6.2f, -20f),
                new Vector3(-32f, -5.0f, -24f),
            };
            for (int i = 0; i < spirePos.Length; i++)
            {
                var spire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                spire.name = $"DistantIsle_{i}";
                spire.transform.SetParent(distantRoot, false);
                spire.transform.localPosition = spirePos[i];
                spire.transform.localScale = new Vector3(3.2f + (i % 2) * 1.4f, 2.2f + (i % 3) * 0.7f, 3.2f);
                DestroyCollider(spire);
                var r = spire.GetComponent<Renderer>();
                if (distantIsleMaterial != null) r.sharedMaterial = distantIsleMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        private void Update()
        {
            if (reducedMotion || _clouds == null || _cloudBasePositions == null) return;
            float t = Time.time * cloudDriftSpeed;
            for (int i = 0; i < _clouds.Length; i++)
            {
                if (_clouds[i] == null) continue;
                Vector3 b = _cloudBasePositions[i];
                _clouds[i].localPosition = new Vector3(b.x + Mathf.Sin(t + i * 1.3f) * 2.2f, b.y + Mathf.Cos(t * 0.7f + i) * 0.18f, b.z);
            }
        }

        private static void DestroyCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
        }
    }
}
