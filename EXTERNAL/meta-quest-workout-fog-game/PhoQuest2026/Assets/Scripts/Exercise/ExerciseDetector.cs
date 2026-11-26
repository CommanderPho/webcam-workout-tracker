using UnityEngine;
using System;

namespace Lumos.Exercise
{
    /// <summary>
    /// Result data from a completed exercise rep.
    /// </summary>
    public struct ExerciseResult
    {
        public string ExerciseName;
        public float PointsEarned;
        public float LumosGain;
        public float Quality; // 0–1, how good the form was
    }

    /// <summary>
    /// Abstract base class for all exercise detectors.
    /// Subclasses implement the specific detection logic for each exercise type.
    /// </summary>
    public abstract class ExerciseDetector : MonoBehaviour
    {
        [Header("Exercise Configuration")]
        [SerializeField] protected ExerciseConfig config;

        [Header("References")]
        [SerializeField] protected OVRCameraRig cameraRig;

        /// <summary>Fired when a rep is successfully completed.</summary>
        public event Action<ExerciseResult> OnRepCompleted;

        /// <summary>Fired during exercise with progress 0–1 toward next rep.</summary>
        public event Action<float> OnRepProgress;

        protected float lastRepTime;
        protected bool isEnabled = true;

        public string ExerciseName => config != null ? config.exerciseName : "Unknown";
        public int RepCount { get; protected set; }

        protected virtual void Start()
        {
            if (cameraRig == null)
                cameraRig = FindObjectOfType<OVRCameraRig>();

            if (config == null)
                Debug.LogError($"[{GetType().Name}] ExerciseConfig not assigned!");
        }

        protected virtual void Update()
        {
            if (!isEnabled) return;

            var gameManager = Lumos.Core.GameManager.Instance;
            if (gameManager == null || gameManager.CurrentState != Lumos.Core.GameManager.GameState.Playing)
                return;

            DetectExercise();
        }

        /// <summary>
        /// Implement exercise-specific detection logic in subclasses.
        /// </summary>
        protected abstract void DetectExercise();

        /// <summary>
        /// Call this when a rep is successfully detected.
        /// Handles cooldown, scoring, haptics, and event firing.
        /// </summary>
        protected void CompleteRep(float quality = 1f)
        {
            // Enforce cooldown
            if (Time.time - lastRepTime < config.cooldownSeconds)
                return;

            lastRepTime = Time.time;
            RepCount++;

            // Build result
            var result = new ExerciseResult
            {
                ExerciseName = config.exerciseName,
                PointsEarned = config.pointsPerRep,
                LumosGain = config.lumosGainPerRep,
                Quality = quality
            };

            // Trigger haptics on both controllers
            TriggerHaptics();

            // Fire event
            OnRepCompleted?.Invoke(result);

            // Register with score manager
            var scoreManager = Lumos.Core.ScoreManager.Instance;
            if (scoreManager != null)
            {
                scoreManager.RegisterRep(result.PointsEarned, result.LumosGain);
            }

            Debug.Log($"[{config.exerciseName}] Rep #{RepCount} completed! Quality: {quality:F2}");
        }

        /// <summary>
        /// Report progress toward the next rep (0–1).
        /// </summary>
        protected void ReportProgress(float progress)
        {
            OnRepProgress?.Invoke(Mathf.Clamp01(progress));
        }

        /// <summary>
        /// Trigger haptic vibration on Quest controllers.
        /// </summary>
        protected void TriggerHaptics()
        {
            if (config == null) return;

            OVRInput.SetControllerVibration(
                config.hapticIntensity, config.hapticIntensity,
                OVRInput.Controller.LTouch);
            OVRInput.SetControllerVibration(
                config.hapticIntensity, config.hapticIntensity,
                OVRInput.Controller.RTouch);

            // Schedule haptic stop
            Invoke(nameof(StopHaptics), config.hapticDuration);
        }

        private void StopHaptics()
        {
            OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.LTouch);
            OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.RTouch);
        }

        public void SetEnabled(bool enabled)
        {
            isEnabled = enabled;
        }

        public void ResetReps()
        {
            RepCount = 0;
        }
    }
}
