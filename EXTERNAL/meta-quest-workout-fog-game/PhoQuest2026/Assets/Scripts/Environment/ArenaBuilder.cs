using UnityEngine;

namespace Lumos.Environment
{
    /// <summary>
    /// Procedurally builds the game arena: circular floor with rune patterns,
    /// ring of ancient pillars, dark skybox, and lighting.
    /// Runs once on scene load — no prefabs or imported assets needed.
    /// </summary>
    public class ArenaBuilder : MonoBehaviour
    {
        [Header("Arena")]
        [SerializeField] private float arenaRadius = 12f;
        [SerializeField] private int pillarCount = 8;
        [SerializeField] private float pillarHeight = 4f;
        [SerializeField] private float pillarRadius = 0.3f;

        [Header("Colors")]
        [SerializeField] private Color floorColor = new Color(0.08f, 0.06f, 0.12f);
        [SerializeField] private Color runeColor = new Color(0.3f, 0.15f, 0.5f);
        [SerializeField] private Color pillarColor = new Color(0.1f, 0.08f, 0.15f);

        private void Start()
        {
            BuildFloor();
            BuildPillars();
            SetupLighting();
            SetupSkybox();
        }

        private void BuildFloor()
        {
            // Main arena floor — large disc
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "ArenaFloor";
            floor.transform.SetParent(transform);
            floor.transform.localPosition = new Vector3(0, -0.05f, 0);
            floor.transform.localScale = new Vector3(arenaRadius * 2f, 0.05f, arenaRadius * 2f);

            var mr = floor.GetComponent<MeshRenderer>();
            Material floorMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            floorMat.color = floorColor;
            floorMat.SetFloat("_Smoothness", 0.7f);
            floorMat.SetFloat("_Metallic", 0.3f);
            mr.material = floorMat;

            // Rune circle (smaller concentric ring)
            for (int i = 0; i < 3; i++)
            {
                float ringRadius = arenaRadius * (0.3f + i * 0.2f);
                CreateRuneRing(ringRadius, 0.05f + i * 0.02f);
            }

            // Center rune platform
            GameObject center = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            center.name = "CenterPlatform";
            center.transform.SetParent(transform);
            center.transform.localPosition = new Vector3(0, 0.01f, 0);
            center.transform.localScale = new Vector3(2f, 0.02f, 2f);

            var cmr = center.GetComponent<MeshRenderer>();
            Material centerMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            centerMat.color = runeColor * 0.5f;
            centerMat.SetColor("_EmissionColor", runeColor * 0.3f);
            centerMat.EnableKeyword("_EMISSION");
            cmr.material = centerMat;
        }

        private void CreateRuneRing(float radius, float width)
        {
            int segments = 32;
            float angleStep = 360f / segments;

            for (int i = 0; i < segments; i += 2) // Every other segment for dashed ring
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                float nextAngle = (i + 1) * angleStep * Mathf.Deg2Rad;

                Vector3 pos = new Vector3(
                    Mathf.Cos(angle) * radius,
                    0.02f,
                    Mathf.Sin(angle) * radius
                );

                GameObject segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
                segment.name = $"RuneSegment_{i}";
                segment.transform.SetParent(transform);
                segment.transform.localPosition = pos;
                segment.transform.localScale = new Vector3(width, 0.01f, radius * angleStep * Mathf.Deg2Rad);

                // Rotate to face center
                float midAngle = (angle + nextAngle) * 0.5f;
                segment.transform.rotation = Quaternion.Euler(0, -midAngle * Mathf.Rad2Deg + 90f, 0);

                // Emissive rune material
                var smr = segment.GetComponent<MeshRenderer>();
                Material runeMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                runeMat.color = runeColor;
                runeMat.SetColor("_EmissionColor", runeColor * 0.5f);
                runeMat.EnableKeyword("_EMISSION");
                smr.material = runeMat;

                // Remove collider for performance
                Destroy(segment.GetComponent<Collider>());
            }
        }

        private void BuildPillars()
        {
            float angleStep = 360f / pillarCount;

            for (int i = 0; i < pillarCount; i++)
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                float radius = arenaRadius * 0.85f;

                Vector3 pos = new Vector3(
                    Mathf.Cos(angle) * radius,
                    pillarHeight * 0.5f,
                    Mathf.Sin(angle) * radius
                );

                GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = $"Pillar_{i}";
                pillar.transform.SetParent(transform);
                pillar.transform.localPosition = pos;
                pillar.transform.localScale = new Vector3(pillarRadius * 2f, pillarHeight * 0.5f, pillarRadius * 2f);

                // Slight random tilt for ruined look
                pillar.transform.rotation = Quaternion.Euler(
                    Random.Range(-5f, 5f), Random.Range(0f, 360f), Random.Range(-3f, 3f));

                var pmr = pillar.GetComponent<MeshRenderer>();
                Material pillarMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                pillarMat.color = pillarColor;
                pillarMat.SetFloat("_Smoothness", 0.2f);
                pmr.material = pillarMat;

                // Small light on some pillars
                if (i % 2 == 0)
                {
                    GameObject lightObj = new GameObject($"PillarLight_{i}");
                    lightObj.transform.SetParent(pillar.transform);
                    lightObj.transform.localPosition = new Vector3(0, 0.8f, 0);
                    Light pl = lightObj.AddComponent<Light>();
                    pl.type = LightType.Point;
                    pl.color = runeColor;
                    pl.intensity = 0.3f;
                    pl.range = 3f;
                    pl.shadows = LightShadows.None;
                }
            }
        }

        private void SetupLighting()
        {
            // Very dim ambient to keep it dark and moody
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.03f, 0.02f, 0.05f);

            // Directional light — very dim moonlight
            GameObject dirLight = new GameObject("MoonLight");
            dirLight.transform.SetParent(transform);
            dirLight.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            Light dl = dirLight.AddComponent<Light>();
            dl.type = LightType.Directional;
            dl.color = new Color(0.15f, 0.12f, 0.25f);
            dl.intensity = 0.15f;
            dl.shadows = LightShadows.Soft;
        }

        private void SetupSkybox()
        {
            // Dark procedural skybox
            Material skyMat = new Material(Shader.Find("Skybox/Procedural"));
            if (skyMat != null)
            {
                skyMat.SetColor("_SkyTint", new Color(0.02f, 0.01f, 0.05f));
                skyMat.SetColor("_GroundColor", new Color(0.01f, 0.01f, 0.02f));
                skyMat.SetFloat("_Exposure", 0.2f);
                skyMat.SetFloat("_AtmosphereThickness", 0.5f);
                RenderSettings.skybox = skyMat;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.05f, 0.02f, 0.08f);
            RenderSettings.fogDensity = 0.03f;
        }
    }
}
