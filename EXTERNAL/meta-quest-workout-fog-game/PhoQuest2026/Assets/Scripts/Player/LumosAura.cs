using UnityEngine;

namespace Lumos.Player
{
    /// <summary>
    /// Visual light aura around the player. Point light + particle system that
    /// scales with lumos radius. Creates the "Lumos" spell effect.
    /// </summary>
    public class LumosAura : MonoBehaviour
    {
        [Header("Light Settings")]
        [SerializeField] private Light auraLight;
        [SerializeField] private float baseLightIntensity = 1.5f;
        [SerializeField] private float maxLightIntensity = 4f;
        [SerializeField] private float lightFlickerSpeed = 3f;
        [SerializeField] private float lightFlickerAmount = 0.1f;

        [Header("Colors")]
        [SerializeField] private Color highPowerColor = new Color(1f, 0.9f, 0.4f);   // warm gold
        [SerializeField] private Color medPowerColor = new Color(0.4f, 0.6f, 1f);     // cool blue
        [SerializeField] private Color lowPowerColor = new Color(0.8f, 0.15f, 0.1f);  // danger red

        [Header("Particle System")]
        [SerializeField] private ParticleSystem auraParticles;
        [SerializeField] private float baseEmissionRate = 10f;
        [SerializeField] private float maxEmissionRate = 80f;

        [Header("Pulse on Rep")]
        [SerializeField] private float repPulseIntensity = 3f;
        [SerializeField] private float repPulseDuration = 0.3f;

        private float currentPulse;
        private float pulseTimer;
        private Core.LumosManager lumosManager;
        private Core.ScoreManager scoreManager;

        private void Start()
        {
            lumosManager = Core.LumosManager.Instance;
            scoreManager = Core.ScoreManager.Instance;

            if (scoreManager != null)
                scoreManager.OnRepCompleted += OnRepCompleted;

            // Create light if not assigned
            if (auraLight == null)
            {
                auraLight = gameObject.AddComponent<Light>();
                auraLight.type = LightType.Point;
                auraLight.shadows = LightShadows.None; // Performance on Quest
                auraLight.renderMode = LightRenderMode.ForcePixel;
            }

            // Create particle system if not assigned
            if (auraParticles == null)
            {
                CreateDefaultParticles();
            }
        }

        private void OnDestroy()
        {
            if (scoreManager != null)
                scoreManager.OnRepCompleted -= OnRepCompleted;
        }

        private void Update()
        {
            if (lumosManager == null)
            {
                lumosManager = Core.LumosManager.Instance;
                return;
            }

            float lumosNorm = lumosManager.LumosNormalized;

            // Update light
            UpdateLight(lumosNorm);

            // Update particles
            UpdateParticles(lumosNorm);

            // Decay pulse
            if (pulseTimer > 0f)
            {
                pulseTimer -= Time.deltaTime;
                currentPulse = Mathf.Lerp(0f, repPulseIntensity, pulseTimer / repPulseDuration);
            }
            else
            {
                currentPulse = 0f;
            }
        }

        private void UpdateLight(float lumosNorm)
        {
            if (auraLight == null) return;

            // Base intensity + pulse + flicker
            float flicker = Mathf.Sin(Time.time * lightFlickerSpeed) * lightFlickerAmount;
            float intensity = Mathf.Lerp(baseLightIntensity, maxLightIntensity, lumosNorm);
            auraLight.intensity = intensity + currentPulse + flicker;

            // Range tied to lumos
            auraLight.range = lumosManager.LumosRadius * 1.5f;

            // Color based on power level
            if (lumosNorm > 0.5f)
                auraLight.color = Color.Lerp(medPowerColor, highPowerColor, (lumosNorm - 0.5f) * 2f);
            else if (lumosNorm > 0.2f)
                auraLight.color = Color.Lerp(lowPowerColor, medPowerColor, (lumosNorm - 0.2f) / 0.3f);
            else
                auraLight.color = lowPowerColor;
        }

        private void UpdateParticles(float lumosNorm)
        {
            if (auraParticles == null) return;

            var emission = auraParticles.emission;
            float rate = Mathf.Lerp(baseEmissionRate, maxEmissionRate, lumosNorm);

            // Boost during combo
            if (scoreManager != null && scoreManager.CurrentCombo > 3)
            {
                rate *= 1.5f;
            }

            emission.rateOverTime = rate + (currentPulse * 20f);

            // Update particle color
            var main = auraParticles.main;
            if (lumosNorm > 0.5f)
                main.startColor = new ParticleSystem.MinMaxGradient(highPowerColor, Color.white);
            else
                main.startColor = new ParticleSystem.MinMaxGradient(medPowerColor, highPowerColor);
        }

        private void OnRepCompleted(int points, float multiplier)
        {
            // Trigger pulse effect
            pulseTimer = repPulseDuration;
            currentPulse = repPulseIntensity * Mathf.Min(multiplier, 3f);

            // Burst particles
            if (auraParticles != null)
            {
                int burstCount = Mathf.RoundToInt(15f * multiplier);
                auraParticles.Emit(burstCount);
            }
        }

        private void CreateDefaultParticles()
        {
            GameObject psObj = new GameObject("AuraParticles");
            psObj.transform.SetParent(transform);
            psObj.transform.localPosition = Vector3.zero;

            auraParticles = psObj.AddComponent<ParticleSystem>();

            var main = auraParticles.main;
            main.startLifetime = 1.5f;
            main.startSpeed = 0.5f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            main.startColor = new ParticleSystem.MinMaxGradient(highPowerColor, Color.white);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            main.gravityModifier = -0.05f; // slight upward float

            var emission = auraParticles.emission;
            emission.rateOverTime = baseEmissionRate;

            var shape = auraParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.5f;

            var colorOverLifetime = auraParticles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(highPowerColor, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

            // Use additive rendering
            var renderer = psObj.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            renderer.material.color = highPowerColor;
        }
    }
}
