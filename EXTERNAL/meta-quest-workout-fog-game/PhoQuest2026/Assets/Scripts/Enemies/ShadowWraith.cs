using UnityEngine;

namespace Lumos.Enemies
{
    /// <summary>
    /// Basic shadow wraith enemy. Dark humanoid silhouette with glowing red eyes
    /// that shuffles toward the player and deals damage on contact.
    /// Low HP — easily destroyed by lumos light.
    /// </summary>
    public class ShadowWraith : EnemyBase
    {
        [Header("Wraith Settings")]
        [SerializeField] private float bobAmplitude = 0.1f;
        [SerializeField] private float bobFrequency = 2f;
        [SerializeField] private float swayAmplitude = 5f;
        [SerializeField] private float swayFrequency = 1.5f;

        private float spawnTime;
        private float baseY;

        public override void Activate(Vector3 spawnPosition, Transform target)
        {
            base.Activate(spawnPosition, target);

            spawnTime = Time.time;
            baseY = spawnPosition.y;

            // Wraith-specific stats
            maxHealth = 80f;
            CurrentHealth = maxHealth;
            moveSpeed = 1.2f;
            contactDamage = 8f;
        }

        protected override void MoveTowardPlayer()
        {
            base.MoveTowardPlayer();

            // Add eerie bobbing and swaying
            float elapsed = Time.time - spawnTime;
            float bob = Mathf.Sin(elapsed * bobFrequency) * bobAmplitude;
            float sway = Mathf.Sin(elapsed * swayFrequency) * swayAmplitude;

            Vector3 pos = transform.position;
            pos.y = baseY + bob;
            transform.position = pos;

            // Apply sway rotation
            transform.rotation *= Quaternion.Euler(0, 0, Mathf.Sin(elapsed * swayFrequency * 0.7f) * sway * 0.5f);
        }
    }
}
