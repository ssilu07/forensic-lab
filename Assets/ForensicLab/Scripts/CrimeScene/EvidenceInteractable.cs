using UnityEngine;

namespace ForensicLab.CrimeScene
{
    public class EvidenceInteractable : MonoBehaviour
    {
        [Header("Evidence Binding")]
        public string evidenceId;
        public bool requiresLuminolReveal = false;
        public bool isBallisticsImpactPoint = false;
        public int ballisticsPointIndex = 0; // 0 = entry/window/glass, 1 = wall/terminal impact

        [Header("Runtime State")]
        public bool isLuminolSprayed = false;
        public bool isDiscovered = false;
        public bool isTagged = false;

        [Header("Visual References")]
        public Renderer targetRenderer;
        public Transform markerSpawnPoint;

        private Material _runtimeMaterial;
        private static readonly int LuminolSprayedProp = Shader.PropertyToID("_LuminolSprayed");

        private void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
            if (targetRenderer != null && requiresLuminolReveal)
            {
                _runtimeMaterial = targetRenderer.material;
                _runtimeMaterial.SetFloat(LuminolSprayedProp, isLuminolSprayed ? 1f : 0f);
            }
            if (markerSpawnPoint == null) markerSpawnPoint = transform;

            if (!requiresLuminolReveal)
            {
                isDiscovered = true;
            }
        }

        public void ApplyLuminolSpray()
        {
            isLuminolSprayed = true;
            if (_runtimeMaterial != null)
            {
                _runtimeMaterial.SetFloat(LuminolSprayedProp, 1f);
            }
        }

        public void ClearLuminolSpray()
        {
            isLuminolSprayed = false;
            isDiscovered = !requiresLuminolReveal;
            if (_runtimeMaterial != null)
            {
                _runtimeMaterial.SetFloat(LuminolSprayedProp, 0f);
            }
        }

        public void ResetForNewCase()
        {
            isTagged = false;
            ClearLuminolSpray();
        }

        public void MarkDiscoveredByUV()
        {
            if (isLuminolSprayed)
            {
                isDiscovered = true;
            }
        }

        public Material GetRuntimeMaterial() => _runtimeMaterial;
    }
}
