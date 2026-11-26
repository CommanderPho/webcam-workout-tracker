using UnityEngine;
using System;

namespace Lumos.Core
{
    /// <summary>
    /// Tracks score, combo multiplier, and rep counts.
    /// Combo system: consecutive reps within a time window increase the multiplier.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        [Header("Combo Settings")]
        [SerializeField] private float comboDecayTime = 3f;
        [SerializeField] private int[] comboThresholds = { 3, 6, 10, 15 };
        [SerializeField] private float[] comboMultipliers = { 1f, 2f, 3f, 5f, 8f };

        public int TotalScore { get; private set; }
        public int CurrentCombo { get; private set; }
        public float ComboMultiplier { get; private set; } = 1f;
        public int TotalReps { get; private set; }
        public float TimeSinceLastRep { get; private set; }

        public event Action<int> OnScoreChanged;
        public event Action<int, float> OnComboChanged; // (combo count, multiplier)
        public event Action<int, float> OnRepCompleted; // (points earned, multiplier)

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
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
                return;

            TimeSinceLastRep += Time.deltaTime;

            // Decay combo if no rep within timeout
            if (CurrentCombo > 0 && TimeSinceLastRep >= comboDecayTime)
            {
                ResetCombo();
            }
        }

        /// <summary>
        /// Register a completed rep. Called by exercise detectors.
        /// </summary>
        public void RegisterRep(float basePoints, float lumosGain)
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
                return;

            // Increment combo
            CurrentCombo++;
            TimeSinceLastRep = 0f;
            UpdateComboMultiplier();

            // Calculate score
            int pointsEarned = Mathf.RoundToInt(basePoints * ComboMultiplier);
            TotalScore += pointsEarned;
            TotalReps++;

            // Notify listeners
            OnComboChanged?.Invoke(CurrentCombo, ComboMultiplier);
            OnScoreChanged?.Invoke(TotalScore);
            OnRepCompleted?.Invoke(pointsEarned, ComboMultiplier);

            // Tell LumosManager about the energy gain
            if (LumosManager.Instance != null)
            {
                LumosManager.Instance.AddLumosEnergy(lumosGain * ComboMultiplier);
            }
        }

        public void ResetScore()
        {
            TotalScore = 0;
            TotalReps = 0;
            ResetCombo();
            OnScoreChanged?.Invoke(TotalScore);
        }

        private void ResetCombo()
        {
            CurrentCombo = 0;
            ComboMultiplier = 1f;
            TimeSinceLastRep = 0f;
            OnComboChanged?.Invoke(CurrentCombo, ComboMultiplier);
        }

        private void UpdateComboMultiplier()
        {
            int multiplierIndex = 0;
            for (int i = 0; i < comboThresholds.Length; i++)
            {
                if (CurrentCombo >= comboThresholds[i])
                    multiplierIndex = i + 1;
            }
            multiplierIndex = Mathf.Min(multiplierIndex, comboMultipliers.Length - 1);
            ComboMultiplier = comboMultipliers[multiplierIndex];
        }
    }
}
