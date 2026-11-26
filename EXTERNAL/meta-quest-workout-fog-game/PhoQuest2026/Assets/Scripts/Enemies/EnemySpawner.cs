using UnityEngine;

namespace Lumos.Enemies
{
    /// <summary>
    /// Spawns enemies at the fog boundary. Spawn rate increases with difficulty.
    /// Enemies emerge from the fog and approach the player.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [SerializeField] private float baseSpawnInterval = 5f;
        [SerializeField] private float minSpawnInterval = 1f;
        [SerializeField] private int maxActiveEnemies = 15;

        [Header("References")]
        [SerializeField] private Transform playerTarget;

        private float nextSpawnTime;
        private Fog.FogController fogController;
        private EnemyPool pool;

        private void Start()
        {
            fogController = Fog.FogController.Instance;
            pool = EnemyPool.Instance;

            if (playerTarget == null)
            {
                var rig = FindObjectOfType<OVRCameraRig>();
                if (rig != null)
                    playerTarget = rig.centerEyeAnchor;
            }

            nextSpawnTime = Time.time + 3f; // Grace period at start
        }

        private void Update()
        {
            var gameManager = Core.GameManager.Instance;
            if (gameManager == null || gameManager.CurrentState != Core.GameManager.GameState.Playing)
                return;

            if (pool == null)
            {
                pool = EnemyPool.Instance;
                return;
            }

            if (fogController == null)
            {
                fogController = Fog.FogController.Instance;
                return;
            }

            if (Time.time >= nextSpawnTime && pool.ActiveCount < maxActiveEnemies)
            {
                SpawnEnemy();
                UpdateNextSpawnTime();
            }
        }

        private void SpawnEnemy()
        {
            EnemyBase enemy = pool.GetEnemy();
            if (enemy == null) return;

            // Spawn at fog boundary
            Vector3 spawnPos = fogController.GetRandomFogEdgePosition();
            spawnPos.y = 0f;

            enemy.Activate(spawnPos, playerTarget);

            Debug.Log($"[EnemySpawner] Spawned enemy at fog edge. Active: {pool.ActiveCount}");
        }

        private void UpdateNextSpawnTime()
        {
            float interval = baseSpawnInterval;

            if (Core.DifficultyManager.Instance != null)
            {
                interval /= Core.DifficultyManager.Instance.SpawnRateMultiplier;
            }

            interval = Mathf.Max(interval, minSpawnInterval);
            nextSpawnTime = Time.time + interval;
        }
    }
}
