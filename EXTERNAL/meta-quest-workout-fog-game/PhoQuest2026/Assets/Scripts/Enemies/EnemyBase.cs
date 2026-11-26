using UnityEngine;
using System;

namespace Lumos.Enemies
{
    /// <summary>
    /// Base enemy class. Enemies emerge from the fog and move toward the player.
    /// They damage the player on contact (no dodging). They are killed by lumos light
    /// (dissolved when the light boundary pushes past them).
    /// </summary>
    public class EnemyBase : MonoBehaviour
    {
        [Header("Enemy Stats")]
        [SerializeField] protected float maxHealth = 100f;
        [SerializeField] protected float moveSpeed = 1.5f;
        [SerializeField] protected float contactDamage = 10f;
        [SerializeField] protected float contactDamageCooldown = 1.5f;
        [SerializeField] protected float lumosDamagePerSecond = 50f;

        [Header("Dissolve Effect")]
        [SerializeField] protected float dissolveSpeed = 2f;

        public float CurrentHealth { get; protected set; }
        public bool IsAlive => CurrentHealth > 0f && !isDying;

        public event Action<EnemyBase> OnDeath;

        protected Transform playerTarget;
        protected float lastContactDamageTime;
        protected bool isDying;
        protected float dissolveProgress;

        // Renderers for dissolve effect
        protected Renderer[] renderers;

        public virtual void Activate(Vector3 spawnPosition, Transform target)
        {
            transform.position = spawnPosition;
            playerTarget = target;
            CurrentHealth = maxHealth;
            isDying = false;
            dissolveProgress = 0f;
            lastContactDamageTime = -contactDamageCooldown;

            renderers = GetComponentsInChildren<Renderer>();

            // Reset material opacity
            foreach (var r in renderers)
            {
                if (r.material.HasProperty("_BaseColor"))
                {
                    Color c = r.material.color;
                    c.a = 1f;
                    r.material.color = c;
                }
            }
        }

        protected virtual void Update()
        {
            if (!IsAlive)
            {
                UpdateDeath();
                return;
            }

            var gameManager = Core.GameManager.Instance;
            if (gameManager == null || gameManager.CurrentState != Core.GameManager.GameState.Playing)
                return;

            // Check if we're inside the lumos light zone — take damage
            CheckLumosDamage();

            // Move toward player
            MoveTowardPlayer();

            // Apply difficulty scaling to speed
            if (Core.DifficultyManager.Instance != null)
            {
                float scaledSpeed = moveSpeed * Core.DifficultyManager.Instance.EnemySpeedMultiplier;
                // Already applied in MoveTowardPlayer
            }
        }

        protected virtual void MoveTowardPlayer()
        {
            if (playerTarget == null) return;

            Vector3 direction = (playerTarget.position - transform.position);
            direction.y = 0; // Stay on ground plane
            direction.Normalize();

            float speed = moveSpeed;
            if (Core.DifficultyManager.Instance != null)
                speed *= Core.DifficultyManager.Instance.EnemySpeedMultiplier;

            transform.position += direction * speed * Time.deltaTime;

            // Face the player
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction);
        }

        protected virtual void CheckLumosDamage()
        {
            var fogController = Fog.FogController.Instance;
            if (fogController == null) return;

            // If this enemy is inside the lumos safe zone (not in fog), take light damage
            if (!fogController.IsInFog(transform.position))
            {
                float distFromEdge = fogController.CurrentFogRadius -
                    Vector3.Distance(
                        new Vector3(transform.position.x, 0, transform.position.z),
                        new Vector3(fogController.transform.position.x, 0, fogController.transform.position.z)
                    );

                // More damage the deeper inside the light zone
                float damageMultiplier = Mathf.Clamp01(distFromEdge / 3f) + 0.5f;
                TakeDamage(lumosDamagePerSecond * damageMultiplier * Time.deltaTime);
            }
        }

        public virtual void TakeDamage(float damage)
        {
            if (!IsAlive) return;

            CurrentHealth -= damage;

            if (CurrentHealth <= 0f)
            {
                CurrentHealth = 0f;
                Die();
            }
        }

        protected virtual void Die()
        {
            isDying = true;
            dissolveProgress = 0f;
            OnDeath?.Invoke(this);
        }

        protected virtual void UpdateDeath()
        {
            // Dissolve animation
            dissolveProgress += dissolveSpeed * Time.deltaTime;

            foreach (var r in renderers)
            {
                if (r == null) continue;
                Color c = r.material.color;
                c.a = 1f - dissolveProgress;
                r.material.color = c;
            }

            // Return to pool when fully dissolved
            if (dissolveProgress >= 1f)
            {
                if (EnemyPool.Instance != null)
                    EnemyPool.Instance.ReturnEnemy(this);
                else
                    gameObject.SetActive(false);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (!IsAlive) return;

            // Damage player on contact
            if (other.CompareTag("Player") || other.GetComponentInParent<Player.PlayerHealth>() != null)
            {
                if (Time.time - lastContactDamageTime >= contactDamageCooldown)
                {
                    lastContactDamageTime = Time.time;

                    float damage = contactDamage;
                    if (Core.DifficultyManager.Instance != null)
                        damage *= Core.DifficultyManager.Instance.EnemyDamageMultiplier;

                    var playerHealth = other.GetComponentInParent<Player.PlayerHealth>();
                    if (playerHealth != null)
                    {
                        playerHealth.TakeDamage(damage);
                    }
                }
            }
        }
    }
}
