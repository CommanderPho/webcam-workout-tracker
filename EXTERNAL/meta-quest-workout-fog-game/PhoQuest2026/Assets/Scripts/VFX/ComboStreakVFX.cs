using UnityEngine;

namespace Lumos.VFX
{
    /// <summary>
    /// Visual feedback for combo streaks. Displays floating combo numbers
    /// and intensifying glow effects as the combo builds.
    /// </summary>
    public class ComboStreakVFX : MonoBehaviour
    {
        [Header("Combo Text")]
        [SerializeField] private float textRiseSpeed = 0.5f;
        [SerializeField] private float textFadeDuration = 1.5f;

        [Header("Ring Effect")]
        [SerializeField] private Color lowComboColor = new Color(0.5f, 0.5f, 1f);
        [SerializeField] private Color highComboColor = new Color(1f, 0.8f, 0.2f);

        private ParticleSystem comboParticles;
        private Core.ScoreManager scoreManager;

        private void Start()
        {
            scoreManager = Core.ScoreManager.Instance;
            if (scoreManager != null)
            {
                scoreManager.OnComboChanged += OnComboChanged;
            }

            CreateComboParticles();
        }

        private void OnDestroy()
        {
            if (scoreManager != null)
                scoreManager.OnComboChanged -= OnComboChanged;
        }

        private void OnComboChanged(int combo, float multiplier)
        {
            if (combo <= 0) return;

            // Emit particles proportional to combo
            int count = Mathf.Min(combo * 2, 30);
            comboParticles.Emit(count);

            // Update color based on multiplier
            var main = comboParticles.main;
            Color color = Color.Lerp(lowComboColor, highComboColor, Mathf.Clamp01(multiplier / 5f));
            main.startColor = color;
        }

        private void CreateComboParticles()
        {
            GameObject obj = new GameObject("ComboParticles");
            obj.transform.SetParent(transform);
            obj.transform.localPosition = Vector3.up * 0.5f;

            comboParticles = obj.AddComponent<ParticleSystem>();

            var main = comboParticles.main;
            main.startLifetime = 1f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.startColor = lowComboColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 100;
            main.gravityModifier = -0.3f;

            var emission = comboParticles.emission;
            emission.rateOverTime = 0;

            var shape = comboParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.3f;

            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            renderer.material.color = lowComboColor;
        }
    }
}
