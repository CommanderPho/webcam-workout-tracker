using UnityEngine;
using System.Collections.Generic;

namespace Lumos.Enemies
{
    /// <summary>
    /// Object pool for enemies to avoid GC allocations during gameplay.
    /// Pre-allocates enemy GameObjects and recycles them.
    /// </summary>
    public class EnemyPool : MonoBehaviour
    {
        public static EnemyPool Instance { get; private set; }

        [Header("Pool Settings")]
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private int initialPoolSize = 20;
        [SerializeField] private int maxPoolSize = 50;

        private Queue<EnemyBase> available = new Queue<EnemyBase>();
        private List<EnemyBase> active = new List<EnemyBase>();

        public int ActiveCount => active.Count;
        public int AvailableCount => available.Count;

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
            // Pre-allocate pool
            for (int i = 0; i < initialPoolSize; i++)
            {
                CreatePooledEnemy();
            }
        }

        /// <summary>
        /// Get an enemy from the pool. Returns null if pool is exhausted.
        /// </summary>
        public EnemyBase GetEnemy()
        {
            EnemyBase enemy = null;

            // Try to get from available pool
            while (available.Count > 0)
            {
                enemy = available.Dequeue();
                if (enemy != null) break;
            }

            // Create new if pool empty and under max
            if (enemy == null && (active.Count + available.Count) < maxPoolSize)
            {
                enemy = CreatePooledEnemy();
            }

            if (enemy != null)
            {
                enemy.gameObject.SetActive(true);
                active.Add(enemy);
            }

            return enemy;
        }

        /// <summary>
        /// Return an enemy to the pool.
        /// </summary>
        public void ReturnEnemy(EnemyBase enemy)
        {
            if (enemy == null) return;

            enemy.gameObject.SetActive(false);
            active.Remove(enemy);
            available.Enqueue(enemy);
        }

        /// <summary>
        /// Return all active enemies to the pool.
        /// </summary>
        public void ReturnAll()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var enemy = active[i];
                if (enemy != null)
                {
                    enemy.gameObject.SetActive(false);
                    available.Enqueue(enemy);
                }
            }
            active.Clear();
        }

        private EnemyBase CreatePooledEnemy()
        {
            GameObject obj;

            if (enemyPrefab != null)
            {
                obj = Instantiate(enemyPrefab, transform);
            }
            else
            {
                // Create procedural enemy if no prefab assigned
                obj = CreateProceduralEnemy();
                obj.transform.SetParent(transform);
            }

            obj.SetActive(false);

            EnemyBase enemy = obj.GetComponent<EnemyBase>();
            if (enemy == null)
                enemy = obj.AddComponent<ShadowWraith>();

            available.Enqueue(enemy);
            return enemy;
        }

        /// <summary>
        /// Creates a simple procedural enemy mesh (dark humanoid silhouette).
        /// </summary>
        private GameObject CreateProceduralEnemy()
        {
            GameObject root = new GameObject("ShadowWraith");

            // Body: dark capsule
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0, 1f, 0);
            body.transform.localScale = new Vector3(0.5f, 0.8f, 0.4f);

            // Head: dark sphere
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(root.transform);
            head.transform.localPosition = new Vector3(0, 2f, 0);
            head.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f);

            // Eyes: small emissive red spheres
            CreateEye(root.transform, new Vector3(-0.08f, 2.05f, 0.15f));
            CreateEye(root.transform, new Vector3(0.08f, 2.05f, 0.15f));

            // Apply dark material
            Material darkMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            darkMat.color = new Color(0.05f, 0.02f, 0.08f, 1f);

            body.GetComponent<Renderer>().material = darkMat;
            head.GetComponent<Renderer>().material = darkMat;

            // Add collider for damage
            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 1.2f, 0);
            col.radius = 0.5f;
            col.height = 2.5f;
            col.isTrigger = true;

            return root;
        }

        private void CreateEye(Transform parent, Vector3 localPos)
        {
            GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = "Eye";
            eye.transform.SetParent(parent);
            eye.transform.localPosition = localPos;
            eye.transform.localScale = new Vector3(0.06f, 0.06f, 0.06f);

            // Remove collider from eye
            Destroy(eye.GetComponent<Collider>());

            // Emissive red material
            Material eyeMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            eyeMat.color = Color.red;
            eyeMat.SetColor("_EmissionColor", Color.red * 3f);
            eyeMat.EnableKeyword("_EMISSION");
            eye.GetComponent<Renderer>().material = eyeMat;
        }
    }
}
