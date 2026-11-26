using UnityEngine;
using System;

namespace Lumos.Player
{
    /// <summary>
    /// Player health system. Takes damage from enemy contact and fog exposure.
    /// Combo streaks slowly restore HP. Game over at 0 HP.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        public static PlayerHealth Instance { get; private set; }

        [Header("Health Settings")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float comboHealRate = 2f; // HP/sec during active combo
        [SerializeField] private float fogDamagePerSecond = 5f;

        [Header("Damage Feedback")]
        [SerializeField] private float damageVignetteIntensity = 0.5f;
        [SerializeField] private float damageVignetteFadeSpeed = 2f;

        public float CurrentHealth { get; private set; }
        public float HealthNormalized => CurrentHealth / maxHealth;
        public bool IsAlive => CurrentHealth > 0f;

        public event Action<float> OnHealthChanged; // normalized 0–1
        public event Action<float> OnDamageTaken;    // damage amount
        public event Action OnPlayerDeath;

        private float currentVignetteIntensity;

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
            CurrentHealth = maxHealth;
            OnHealthChanged?.Invoke(HealthNormalized);
        }

        private void Update()
        {
            if (!IsAlive) return;

            var gm = Core.GameManager.Instance;
            if (gm == null || gm.CurrentState != Core.GameManager.GameState.Playing)
                return;

            // Combo healing
            if (Core.ScoreManager.Instance != null && Core.ScoreManager.Instance.CurrentCombo > 0)
            {
                float healAmount = comboHealRate * Time.deltaTime;
                CurrentHealth = Mathf.Min(CurrentHealth + healAmount, maxHealth);
                OnHealthChanged?.Invoke(HealthNormalized);
            }

            // Fog damage when player is inside the fog
            CheckFogDamage();

            // Fade damage vignette
            if (currentVignetteIntensity > 0f)
            {
                currentVignetteIntensity -= damageVignetteFadeSpeed * Time.deltaTime;
                currentVignetteIntensity = Mathf.Max(0f, currentVignetteIntensity);
                // Apply to OVR vignette if available
                ApplyVignette(currentVignetteIntensity);
            }
        }

        public void TakeDamage(float damage)
        {
            if (!IsAlive) return;

            CurrentHealth -= damage;
            CurrentHealth = Mathf.Max(0f, CurrentHealth);

            OnDamageTaken?.Invoke(damage);
            OnHealthChanged?.Invoke(HealthNormalized);

            // Visual feedback
            currentVignetteIntensity = damageVignetteIntensity;
            ApplyVignette(currentVignetteIntensity);

            // Haptic feedback
            OVRInput.SetControllerVibration(0.8f, 0.8f, OVRInput.Controller.LTouch);
            OVRInput.SetControllerVibration(0.8f, 0.8f, OVRInput.Controller.RTouch);
            Invoke(nameof(StopDamageHaptics), 0.2f);

            Debug.Log($"[PlayerHealth] Took {damage:F1} damage. HP: {CurrentHealth:F1}/{maxHealth}");

            if (CurrentHealth <= 0f)
            {
                Die();
            }
        }

        public void Heal(float amount)
        {
            if (!IsAlive) return;

            CurrentHealth = Mathf.Min(CurrentHealth + amount, maxHealth);
            OnHealthChanged?.Invoke(HealthNormalized);
        }

        public void ResetHealth()
        {
            CurrentHealth = maxHealth;
            currentVignetteIntensity = 0f;
            OnHealthChanged?.Invoke(HealthNormalized);
        }

        private void CheckFogDamage()
        {
            var fogController = Fog.FogController.Instance;
            if (fogController == null) return;

            if (fogController.IsInFog(transform.position))
            {
                TakeDamage(fogDamagePerSecond * Time.deltaTime);
            }
        }

        private void Die()
        {
            Debug.Log("[PlayerHealth] Player died!");
            OnPlayerDeath?.Invoke();

            if (Core.GameManager.Instance != null)
                Core.GameManager.Instance.TriggerGameOver();
        }

        private void ApplyVignette(float intensity)
        {
            // In a full implementation, this would control a post-processing vignette
            // or use OVRManager.SetColorScaleAndOffset for screen darkening
        }

        private void StopDamageHaptics()
        {
            OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.LTouch);
            OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.RTouch);
        }
    }
}
