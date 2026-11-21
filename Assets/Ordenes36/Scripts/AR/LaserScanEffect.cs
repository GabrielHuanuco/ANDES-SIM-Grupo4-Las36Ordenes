using System.Collections;
using UnityEngine;

namespace AndesSim.Ordenes36
{
    /// <summary>
    /// Efecto visual AR al detectar el marcador: barre un haz láser holográfico
    /// sobre el perímetro real de la hoja impresa (20 x 14.1 cm).
    /// </summary>
    public class LaserScanEffect : MonoBehaviour
    {
        public float markerWidth = 0.20f;
        public float markerDepth = 0.1414f;
        public float sweepDuration = 0.45f;

        Transform _beam;
        Renderer _beamRenderer;
        MaterialPropertyBlock _mpb;
        Coroutine _routine;

        static readonly Color LaserColor = new Color(0.22f, 0.95f, 0.54f, 0.92f);

        public void Initialize(Material hologramMat)
        {
            if (_beam != null) return;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Laser_Scan_Beam";
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }

            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(markerWidth * 1.04f, 0.0025f, 0.0075f);
            go.transform.localPosition = new Vector3(0f, 0.004f, -markerDepth * 0.5f);

            _beamRenderer = go.GetComponent<MeshRenderer>();
            if (_beamRenderer != null)
            {
                if (hologramMat != null) _beamRenderer.sharedMaterial = hologramMat;
                _beamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _beamRenderer.receiveShadows = false;
            }

            _beam = go.transform;
            go.SetActive(false);
        }

        public void PlaySweep()
        {
            if (_beam == null || !isActiveAndEnabled) return;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(SweepRoutine());
        }

        IEnumerator SweepRoutine()
        {
            _beam.gameObject.SetActive(true);
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            float zStart = -markerDepth * 0.52f;
            float zEnd = markerDepth * 0.52f;
            float elapsed = 0f;

            while (elapsed < sweepDuration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, sweepDuration));
                float z = Mathf.Lerp(zStart, zEnd, u);
                _beam.localPosition = new Vector3(0f, 0.005f, z);

                float alpha = Mathf.Sin(u * Mathf.PI);
                if (_beamRenderer != null)
                {
                    _beamRenderer.GetPropertyBlock(_mpb);
                    var c = LaserColor;
                    c.a = alpha;
                    _mpb.SetColor("_BaseColor", c);
                    _mpb.SetColor("_Color", c);
                    _beamRenderer.SetPropertyBlock(_mpb);
                }
                yield return null;
            }

            _beam.gameObject.SetActive(false);
            _routine = null;
        }
    }
}
