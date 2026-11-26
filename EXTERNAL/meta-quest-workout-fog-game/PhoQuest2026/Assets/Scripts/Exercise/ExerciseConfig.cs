using UnityEngine;

namespace Lumos.Exercise
{
    /// <summary>
    /// ScriptableObject for per-exercise tuning parameters.
    /// Create via Assets → Create → Lumos → Exercise Config.
    /// </summary>
    [CreateAssetMenu(fileName = "NewExerciseConfig", menuName = "Lumos/Exercise Config")]
    public class ExerciseConfig : ScriptableObject
    {
        [Header("Exercise Identity")]
        public string exerciseName = "Exercise";
        public string description = "Perform the exercise to generate lumos.";

        [Header("Scoring")]
        [Tooltip("Base points awarded per completed rep")]
        public float pointsPerRep = 100f;

        [Tooltip("Base lumos energy gained per rep")]
        public float lumosGainPerRep = 0.5f;

        [Header("Detection Tuning")]
        [Tooltip("Minimum time between counted reps (prevents spam)")]
        public float cooldownSeconds = 0.8f;

        [Tooltip("Velocity threshold for motion-based detection (m/s)")]
        public float velocityThreshold = 1.5f;

        [Tooltip("Position displacement threshold (meters)")]
        public float positionThreshold = 0.3f;

        [Tooltip("Angle threshold for joint comparison (degrees)")]
        public float angleThreshold = 30f;

        [Header("Haptic Feedback")]
        [Tooltip("Haptic vibration intensity on rep completion (0-1)")]
        [Range(0f, 1f)]
        public float hapticIntensity = 0.5f;

        [Tooltip("Haptic vibration duration in seconds")]
        public float hapticDuration = 0.15f;
    }
}
