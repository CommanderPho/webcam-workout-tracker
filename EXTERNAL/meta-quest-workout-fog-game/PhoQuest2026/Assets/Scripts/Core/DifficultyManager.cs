using UnityEngine;
using System;

namespace Lumos.Core
{
    /// <summary>
    /// Progressive difficulty scaling for endless survival mode.
    /// Controls fog encroachment speed, enemy spawn rate, lumos decay rate, etc.
    /// Gentle ramp for first 2 minutes, then steeper curve.
    /// </summary>
    public class DifficultyManager : MonoBehaviour
    {
        public static DifficultyManager Instance { get; private set; }

        [Header("Difficulty Curve")]
        [Tooltip("Time in seconds for gentle ramp phase")]
        [SerializeField] private float gentlePhaseSeconds = 120f;

        [Tooltip("Maximum multiplier the difficulty can reach")]
        [SerializeField] private float maxDifficultyMultiplier = 5f;

        [Header("Scaling Factors")]
        [SerializeField] private float decayRateScaling = 1.5f;
        [SerializeField] private float spawnRateScaling = 2f;
        [SerializeField] private float enemySpeedScaling = 1.3f;
        [SerializeField] private float enemyDamageScaling = 1.5f;

        /// <summary>Normalized difficulty 0–1 (0 = start, 1 = max difficulty).</summary>
        public float DifficultyLevel { get; private set; }

        /// <summary>Multiplier for lumos decay rate.</summary>
        public float DecayRateMultiplier => 1f + (DifficultyLevel * decayRateScaling);

        /// <summary>Multiplier for enemy spawn rate.</summary>
        public float SpawnRateMultiplier => 1f + (DifficultyLevel * spawnRateScaling);

        /// <summary>Multiplier for enemy movement speed.</summary>
        public float EnemySpeedMultiplier => 1f + (DifficultyLevel * enemySpeedScaling);

        /// <summary>Multiplier for enemy damage.</summary>
        public float EnemyDamageMultiplier => 1f + (DifficultyLevel * enemyDamageScaling);

        public event Action<float> OnDifficultyChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameManager.GameState.Playing)
                return;

            float elapsed = GameManager.Instance.SessionTime;
            float previousLevel = DifficultyLevel;

            // Two-phase curve: gentle ramp then steeper
            if (elapsed < gentlePhaseSeconds)
            {
                // Gentle phase: linear ramp 0 → 0.3
                DifficultyLevel = (elapsed / gentlePhaseSeconds) * 0.3f;
            }
            else
            {
                // Steeper phase: asymptotic approach to max
                float excess = elapsed - gentlePhaseSeconds;
                float steepFactor = 1f - Mathf.Exp(-excess / 300f); // 300s time constant
                DifficultyLevel = 0.3f + steepFactor * 0.7f;
            }

            DifficultyLevel = Mathf.Clamp01(DifficultyLevel);

            if (Mathf.Abs(DifficultyLevel - previousLevel) > 0.01f)
            {
                OnDifficultyChanged?.Invoke(DifficultyLevel);
            }
        }

        public void ResetDifficulty()
        {
            DifficultyLevel = 0f;
            OnDifficultyChanged?.Invoke(DifficultyLevel);
        }
    }
}
