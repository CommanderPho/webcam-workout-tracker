using UnityEngine;
using System;

namespace Lumos.Core
{
    /// <summary>
    /// Heart of the game mechanic. Maintains a "lumos radius" representing how far
    /// the player's light pushes back the fog. Radius constantly decays and is restored
    /// by exercise reps. Game over when radius hits zero.
    /// </summary>
    public class LumosManager : MonoBehaviour
    {
        public static LumosManager Instance { get; private set; }

        [Header("Lumos Settings")]
        [SerializeField] private float initialRadius = 8f;
        [SerializeField] private float maxRadius = 20f;
        [SerializeField] private float minRadius = 0f;
        [SerializeField] private float baseDecayRate = 0.15f;
        [SerializeField] private float baseGainPerRep = 0.5f;

        [Header("Visual Feedback")]
        [SerializeField] private Light lumosLight;
        [SerializeField] private float lightIntensityMultiplier = 2f;
        [SerializeField] private Color highLumosColor = new Color(1f, 0.85f, 0.3f); // warm gold
        [SerializeField] private Color lowLumosColor = new Color(0.2f, 0.3f, 0.8f);  // dim blue
        [SerializeField] private Color criticalLumosColor = new Color(0.8f, 0.1f, 0.1f); // danger red

        /// <summary>Current radius of the lumos light sphere in meters.</summary>
        public float LumosRadius { get; private set; }

        /// <summary>Normalized lumos (0 = dead, 1 = max radius).</summary>
        public float LumosNormalized => Mathf.InverseLerp(minRadius, maxRadius, LumosRadius);

        /// <summary>Current decay rate (affected by difficulty).</summary>
        public float CurrentDecayRate { get; set; }

        public event Action<float> OnLumosChanged; // normalized value
        public event Action<float> OnLumosEnergyAdded; // energy amount
        public event Action OnLumosDepleted;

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
            ResetLumos();
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameManager.GameState.Playing)
                return;

            // Constant decay
            float decayRate = CurrentDecayRate;
            if (DifficultyManager.Instance != null)
                decayRate *= DifficultyManager.Instance.DecayRateMultiplier;

            LumosRadius -= decayRate * Time.deltaTime;
            LumosRadius = Mathf.Clamp(LumosRadius, minRadius, maxRadius);

            // Update visuals
            UpdateLightVisuals();
            OnLumosChanged?.Invoke(LumosNormalized);

            // Check for death
            if (LumosRadius <= minRadius)
            {
                OnLumosDepleted?.Invoke();
                if (GameManager.Instance != null)
                    GameManager.Instance.TriggerGameOver();
            }
        }

        /// <summary>
        /// Add lumos energy from a completed rep.
        /// </summary>
        public void AddLumosEnergy(float energy)
        {
            float previousRadius = LumosRadius;
            LumosRadius += energy;
            LumosRadius = Mathf.Clamp(LumosRadius, minRadius, maxRadius);

            OnLumosEnergyAdded?.Invoke(energy);
            OnLumosChanged?.Invoke(LumosNormalized);

            Debug.Log($"[LumosManager] +{energy:F2} lumos → Radius: {LumosRadius:F2}m (was {previousRadius:F2}m)");
        }

        public void ResetLumos()
        {
            LumosRadius = initialRadius;
            CurrentDecayRate = baseDecayRate;
            UpdateLightVisuals();
            OnLumosChanged?.Invoke(LumosNormalized);
        }

        private void UpdateLightVisuals()
        {
            if (lumosLight == null) return;

            lumosLight.range = LumosRadius * 2f;
            lumosLight.intensity = LumosNormalized * lightIntensityMultiplier;

            // Color shifts based on lumos level
            if (LumosNormalized > 0.3f)
                lumosLight.color = Color.Lerp(lowLumosColor, highLumosColor, LumosNormalized);
            else
                lumosLight.color = Color.Lerp(criticalLumosColor, lowLumosColor, LumosNormalized / 0.3f);
        }
    }
}
