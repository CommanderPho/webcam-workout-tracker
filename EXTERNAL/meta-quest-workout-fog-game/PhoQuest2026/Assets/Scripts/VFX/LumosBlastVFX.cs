using UnityEngine;

namespace Lumos.VFX
{
    /// <summary>
    /// Light explosion burst effect on rep completion.
    /// Scales with combo multiplier — bigger combo = bigger burst.
    /// </summary>
    public class LumosBlastVFX : MonoBehaviour
    {
        [Header("Blast Settings")]
        [SerializeField] private float baseParticleCount = 20f;
        [SerializeField] private float baseBlastRadius = 1f;
        [SerializeField] private float blastDuration = 0.5f;
        [SerializeField] private Color blastColor = new Color(1f, 0.9f, 0.4f);

        private ParticleSystem blastParticles;
        private Light blastLight;
        private float lightTimer;

        private void Awake()
        {
            CreateBlastEffect();
        }

        private void Start()
        {
            var scoreManager = Core.ScoreManager.Instance;
            if (scoreManager != null)
                scoreManager.OnRepCompleted += OnRepCompleted;
        }

        private void OnDestroy()
        {
            var scoreManager = Core.ScoreManager.Instance;
            if (scoreManager != null)
                scoreManager.OnRepCompleted -= OnRepCompleted;
        }

        private void Update()
        {
            if (lightTimer > 0f)
            {
                lightTimer -= Time.deltaTime;
                if (blastLight != null)
                    blastLight.intensity = Mathf.Lerp(0f, 5f, lightTimer / blastDuration);
            }
        }

        private void OnRepCompleted(int points, float multiplier)
        {
            // Scale effect with multiplier
            int burstCount = Mathf.RoundToInt(baseParticleCount * Mathf.Min(multiplier, 5f));
            blastParticles.Emit(burstCount);

            // Flash light
            if (blastLight != null)
            {
                blastLight.intensity = 5f * multiplier;
                blastLight.range = baseBlastRadius * multiplier;
                lightTimer = blastDuration;
            }
        }

        private void CreateBlastEffect()
        {
            // Particle system
            blastParticles = gameObject.AddComponent<ParticleSystem>();

            var main = blastParticles.main;
            main.startLifetime = 0.8f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.1f);
            main.startColor = blastColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            main.gravityModifier = -0.2f;

            var emission = blastParticles.emission;
            emission.rateOverTime = 0; // Only manual bursts

            var shape = blastParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;

            var colorOverLifetime = blastParticles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(blastColor, 0f),
                    new GradientColorKey(Color.white, 0.3f),
                    new GradientColorKey(blastColor, 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.5f, 0.5f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

            var sizeOverLifetime = blastParticles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f,
                AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            // Renderer
            var renderer = GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            renderer.material.color = blastColor;

            // Light flash
            blastLight = gameObject.AddComponent<Light>();
            blastLight.type = LightType.Point;
            blastLight.color = blastColor;
            blastLight.intensity = 0f;
            blastLight.range = baseBlastRadius;
            blastLight.shadows = LightShadows.None;
        }
    }
}
