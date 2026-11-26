using UnityEngine;

namespace Lumos.Fog
{
    /// <summary>
    /// Individual fog wall segment. Part of the fog ring.
    /// Handles positioning, rotation, and visual properties for one segment.
    /// </summary>
    public class FogWall : MonoBehaviour
    {
        private float angleInDegrees;
        private float height;
        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock propBlock;

        // Animation
        private float scrollOffset;
        private float pulsePhase;

        public void Initialize(float angle, float wallHeight, Material material)
        {
            angleInDegrees = angle;
            height = wallHeight;

            meshRenderer = GetComponent<MeshRenderer>();
            propBlock = new MaterialPropertyBlock();

            if (material != null && meshRenderer != null)
            {
                meshRenderer.material = new Material(material);
            }

            // Random phase offset for visual variation
            pulsePhase = Random.Range(0f, Mathf.PI * 2f);
            scrollOffset = Random.Range(0f, 1f);
        }

        /// <summary>
        /// Update position based on current fog radius.
        /// </summary>
        public void UpdatePosition(float radius, Vector3 center)
        {
            float angleRad = angleInDegrees * Mathf.Deg2Rad;

            // Position on the ring
            Vector3 pos = center + new Vector3(
                Mathf.Cos(angleRad) * radius,
                0f,
                Mathf.Sin(angleRad) * radius
            );

            transform.position = pos;

            // Face inward (toward the center/player)
            Vector3 dirToCenter = (center - pos).normalized;
            dirToCenter.y = 0;
            if (dirToCenter.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(dirToCenter);
            }

            // Animate material properties
            UpdateMaterialAnimation();
        }

        public void SetColor(Color color)
        {
            if (meshRenderer == null) return;

            meshRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor("_BaseColor", color);
            meshRenderer.SetPropertyBlock(propBlock);
        }

        private void UpdateMaterialAnimation()
        {
            if (meshRenderer == null) return;

            // Pulsing opacity for eerie effect
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 0.5f + pulsePhase);

            meshRenderer.GetPropertyBlock(propBlock);
            propBlock.SetFloat("_ScrollOffset", Time.time * 0.1f + scrollOffset);
            propBlock.SetFloat("_Pulse", pulse);
            meshRenderer.SetPropertyBlock(propBlock);
        }
    }
}
