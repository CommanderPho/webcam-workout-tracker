using UnityEngine;
using System.Collections.Generic;

namespace Lumos.Fog
{
    /// <summary>
    /// Master controller for the fog enclosure. Creates a ring of fog wall segments
    /// around the player arena. The fog radius is inversely tied to LumosManager.lumosRadius:
    /// more lumos → fog retreats, less lumos → fog encroaches.
    /// </summary>
    public class FogController : MonoBehaviour
    {
        public static FogController Instance { get; private set; }

        [Header("Fog Ring Configuration")]
        [Tooltip("Number of fog wall segments in the ring")]
        [SerializeField] private int segmentCount = 16;

        [Tooltip("Height of each fog wall segment")]
        [SerializeField] private float fogHeight = 6f;

        [Tooltip("Maximum fog ring radius (furthest fog can go)")]
        [SerializeField] private float maxFogRadius = 25f;

        [Tooltip("Minimum fog ring radius (closest fog comes before game over)")]
        [SerializeField] private float minFogRadius = 1f;

        [Tooltip("Smoothing speed for fog movement")]
        [SerializeField] private float fogMoveSmoothing = 2f;

        [Header("Visual Settings")]
        [SerializeField] private Color fogBaseColor = new Color(0.15f, 0.05f, 0.2f, 0.8f);
        [SerializeField] private Color fogDangerColor = new Color(0.5f, 0.05f, 0.1f, 0.9f);
        [SerializeField] private Material fogMaterial;

        [Header("Particle Fog")]
        [SerializeField] private ParticleSystem fogParticlesPrefab;
        [SerializeField] private int particleRingCount = 8;

        /// <summary>Current actual fog ring radius.</summary>
        public float CurrentFogRadius { get; private set; }

        /// <summary>Target fog ring radius (lerps toward this).</summary>
        public float TargetFogRadius { get; private set; }

        private List<FogWall> fogWalls = new List<FogWall>();
        private List<ParticleSystem> fogParticles = new List<ParticleSystem>();
        private Core.LumosManager lumosManager;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            lumosManager = Core.LumosManager.Instance;
            CreateFogRing();
            CreateParticleRing();
        }

        private void Update()
        {
            if (lumosManager == null)
            {
                lumosManager = Core.LumosManager.Instance;
                return;
            }

            // Fog radius is inverse of lumos radius
            // More lumos → bigger safe zone → fog further away
            TargetFogRadius = lumosManager.LumosRadius;

            // Smooth the fog movement
            CurrentFogRadius = Mathf.Lerp(CurrentFogRadius, TargetFogRadius, fogMoveSmoothing * Time.deltaTime);
            CurrentFogRadius = Mathf.Clamp(CurrentFogRadius, minFogRadius, maxFogRadius);

            // Update all fog walls
            UpdateFogWalls();
            UpdateFogParticles();
            UpdateFogColor();
        }

        private void CreateFogRing()
        {
            float angleStep = 360f / segmentCount;

            for (int i = 0; i < segmentCount; i++)
            {
                float angle = i * angleStep;

                // Create fog wall quad
                GameObject wallObj = CreateFogQuad($"FogWall_{i}");
                wallObj.transform.SetParent(transform);

                FogWall wall = wallObj.AddComponent<FogWall>();
                wall.Initialize(angle, fogHeight, fogMaterial);
                fogWalls.Add(wall);
            }

            CurrentFogRadius = maxFogRadius;
        }

        private GameObject CreateFogQuad(string name)
        {
            GameObject obj = new GameObject(name);

            MeshFilter mf = obj.AddComponent<MeshFilter>();
            MeshRenderer mr = obj.AddComponent<MeshRenderer>();

            // Create a tall quad mesh
            float width = 2f * Mathf.PI * maxFogRadius / segmentCount * 1.2f; // slight overlap
            Mesh mesh = new Mesh();
            mesh.vertices = new Vector3[]
            {
                new Vector3(-width / 2, 0, 0),
                new Vector3(width / 2, 0, 0),
                new Vector3(-width / 2, fogHeight, 0),
                new Vector3(width / 2, fogHeight, 0)
            };
            mesh.uv = new Vector2[]
            {
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(0, 1), new Vector2(1, 1)
            };
            mesh.triangles = new int[] { 0, 2, 1, 1, 2, 3 };
            mesh.RecalculateNormals();

            mf.mesh = mesh;

            if (fogMaterial != null)
                mr.material = fogMaterial;
            else
                mr.material = CreateDefaultFogMaterial();

            return obj;
        }

        private Material CreateDefaultFogMaterial()
        {
            // Create a basic transparent material if none assigned
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetFloat("_Surface", 1); // Transparent
            mat.SetFloat("_Blend", 0);   // Alpha
            mat.SetFloat("_AlphaClip", 0);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.color = fogBaseColor;
            return mat;
        }

        private void CreateParticleRing()
        {
            if (fogParticlesPrefab == null) return;

            float angleStep = 360f / particleRingCount;
            for (int i = 0; i < particleRingCount; i++)
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                ParticleSystem ps = Instantiate(fogParticlesPrefab, transform);
                ps.gameObject.name = $"FogParticles_{i}";
                fogParticles.Add(ps);
            }
        }

        private void UpdateFogWalls()
        {
            for (int i = 0; i < fogWalls.Count; i++)
            {
                fogWalls[i].UpdatePosition(CurrentFogRadius, transform.position);
            }
        }

        private void UpdateFogParticles()
        {
            if (fogParticles.Count == 0) return;

            float angleStep = 360f / fogParticles.Count;
            for (int i = 0; i < fogParticles.Count; i++)
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                Vector3 pos = transform.position + new Vector3(
                    Mathf.Cos(angle) * CurrentFogRadius,
                    fogHeight * 0.3f,
                    Mathf.Sin(angle) * CurrentFogRadius
                );
                fogParticles[i].transform.position = pos;
            }
        }

        private void UpdateFogColor()
        {
            // Shift color toward danger as fog gets closer
            float dangerFactor = 1f - Mathf.InverseLerp(minFogRadius, maxFogRadius * 0.5f, CurrentFogRadius);
            Color currentColor = Color.Lerp(fogBaseColor, fogDangerColor, dangerFactor);

            foreach (var wall in fogWalls)
            {
                wall.SetColor(currentColor);
            }
        }

        /// <summary>
        /// Get a random position on the fog boundary (for enemy spawning).
        /// </summary>
        public Vector3 GetRandomFogEdgePosition()
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            return transform.position + new Vector3(
                Mathf.Cos(angle) * CurrentFogRadius,
                0f,
                Mathf.Sin(angle) * CurrentFogRadius
            );
        }

        /// <summary>
        /// Check if a world position is inside the fog (outside the safe zone).
        /// </summary>
        public bool IsInFog(Vector3 worldPosition)
        {
            float dist = Vector3.Distance(
                new Vector3(worldPosition.x, 0, worldPosition.z),
                new Vector3(transform.position.x, 0, transform.position.z)
            );
            return dist > CurrentFogRadius;
        }
    }
}
