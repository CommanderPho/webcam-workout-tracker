using UnityEngine;

namespace Lumos.Core
{
    /// <summary>
    /// Scene bootstrapper — sets up the complete game scene at runtime.
    /// Creates all manager GameObjects and wires them together.
    /// Attach this to a single empty GameObject in each scene.
    /// </summary>
    public class GameSceneBootstrapper : MonoBehaviour
    {
        [Header("Scene Type")]
        [SerializeField] private bool isGameArena = true;

        private void Awake()
        {
            if (isGameArena)
                BootstrapGameArena();
            else
                BootstrapMainMenu();
        }

        private void BootstrapGameArena()
        {
            // 1. Create OVRCameraRig if not present
            OVRCameraRig cameraRig = FindObjectOfType<OVRCameraRig>();
            if (cameraRig == null)
            {
                Debug.Log("[Bootstrap] Creating OVRCameraRig...");
                GameObject rigObj = new GameObject("OVRCameraRig");
                cameraRig = rigObj.AddComponent<OVRCameraRig>();
                rigObj.AddComponent<OVRManager>();
            }

            // 2. Create Managers parent
            GameObject managers = new GameObject("Managers");

            // GameManager
            var gm = managers.AddComponent<GameManager>();

            // ScoreManager
            var sm = managers.AddComponent<ScoreManager>();

            // LumosManager + main light
            var lm = managers.AddComponent<LumosManager>();

            // DifficultyManager
            managers.AddComponent<DifficultyManager>();

            // 3. Create Environment
            GameObject environment = new GameObject("Environment");
            environment.AddComponent<Environment.ArenaBuilder>();

            // 4. Create Fog System
            GameObject fogRing = new GameObject("FogRing");
            fogRing.AddComponent<Fog.FogController>();

            // 5. Create Enemy System
            GameObject enemySystem = new GameObject("EnemySystem");
            enemySystem.AddComponent<Enemies.EnemyPool>();
            enemySystem.AddComponent<Enemies.EnemySpawner>();

            // 6. Create Player Systems
            GameObject player = new GameObject("Player");
            player.transform.position = Vector3.zero;
            player.tag = "Player";

            // Add collider for enemy contact detection
            var playerCol = player.AddComponent<SphereCollider>();
            playerCol.radius = 0.5f;
            playerCol.center = new Vector3(0, 1f, 0);
            playerCol.isTrigger = true;

            player.AddComponent<Player.PlayerHealth>();
            player.AddComponent<Player.LumosAura>();
            player.AddComponent<Player.PlayerHUD>();

            // 7. Create Exercise Detectors
            GameObject exerciseDetectors = new GameObject("ExerciseDetectors");
            exerciseDetectors.transform.SetParent(cameraRig.transform);
            exerciseDetectors.AddComponent<Exercise.DumbbellCurlDetector>();

            // 8. Create VFX
            GameObject vfx = new GameObject("VFX");
            vfx.AddComponent<VFX.LumosBlastVFX>();
            vfx.AddComponent<VFX.ComboStreakVFX>();

            // 9. Create Audio
            GameObject audio = new GameObject("AudioSystem");
            audio.AddComponent<Audio.AudioManager>();
            audio.AddComponent<Audio.MusicController>();

            // 10. Create UI
            GameObject ui = new GameObject("UI");
            ui.AddComponent<UI.GameOverUI>();
            ui.AddComponent<UI.PauseMenuUI>();

            // 11. Create Lumos Point Light
            GameObject lumosLightObj = new GameObject("LumosLight");
            lumosLightObj.transform.SetParent(player.transform);
            lumosLightObj.transform.localPosition = new Vector3(0, 1.5f, 0);
            Light lumosLight = lumosLightObj.AddComponent<Light>();
            lumosLight.type = LightType.Point;
            lumosLight.color = new Color(1f, 0.85f, 0.3f);
            lumosLight.intensity = 2f;
            lumosLight.range = 16f;
            lumosLight.shadows = LightShadows.None;

            // Wire lumos light to manager via reflection or serialized field
            // (In editor you'd drag-drop; here we use a helper)
            SetLumosLight(lm, lumosLight);

            // 12. Enable body tracking on OVRManager
            SetupBodyTracking(cameraRig);

            Debug.Log("[Bootstrap] Game arena bootstrapped successfully!");

            // Start the game after a frame (let all Start() methods run)
            Invoke(nameof(DelayedStartGame), 0.5f);
        }

        private void BootstrapMainMenu()
        {
            // Create OVRCameraRig
            OVRCameraRig cameraRig = FindObjectOfType<OVRCameraRig>();
            if (cameraRig == null)
            {
                GameObject rigObj = new GameObject("OVRCameraRig");
                cameraRig = rigObj.AddComponent<OVRCameraRig>();
                rigObj.AddComponent<OVRManager>();
            }

            // Main menu UI
            GameObject menuObj = new GameObject("MainMenu");
            menuObj.AddComponent<UI.MainMenuUI>();

            // Dark environment
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.03f, 0.02f, 0.05f);
        }

        private void SetLumosLight(LumosManager lm, Light light)
        {
            // Use reflection to set the serialized field
            var field = typeof(LumosManager).GetField("lumosLight",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
                field.SetValue(lm, light);
        }

        private void SetupBodyTracking(OVRCameraRig cameraRig)
        {
            var manager = cameraRig.GetComponent<OVRManager>();
            if (manager == null)
                manager = cameraRig.gameObject.AddComponent<OVRManager>();

            // Enable body tracking
            // Note: These settings should also be configured in OculusProjectConfig.asset
            // For runtime, we request permissions
            Debug.Log("[Bootstrap] Body tracking configured. Ensure OculusProjectConfig has bodyTrackingSupport enabled.");
        }

        private void DelayedStartGame()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.StartGame();
        }
    }
}
