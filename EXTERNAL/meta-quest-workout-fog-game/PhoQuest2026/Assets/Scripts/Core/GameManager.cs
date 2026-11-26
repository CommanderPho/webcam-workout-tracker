using UnityEngine;
using UnityEngine.SceneManagement;
using System;

namespace Lumos.Core
{
    /// <summary>
    /// Master game state machine. Singleton that orchestrates all other managers.
    /// Handles the full game lifecycle: Menu → Countdown → Playing → Paused → GameOver.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public enum GameState
        {
            MainMenu,
            Countdown,
            Playing,
            Paused,
            GameOver
        }

        [Header("Game Settings")]
        [SerializeField] private float countdownDuration = 3f;

        [Header("References")]
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private LumosManager lumosManager;
        [SerializeField] private DifficultyManager difficultyManager;

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public float SessionTime { get; private set; }
        public float CountdownTimer { get; private set; }

        public event Action<GameState> OnGameStateChanged;
        public event Action<float> OnCountdownTick;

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
            // Listen for headset mount/unmount for auto-pause
            OVRManager.HMDMounted += OnHMDMounted;
            OVRManager.HMDUnmounted += OnHMDUnmounted;
        }

        private void OnDestroy()
        {
            OVRManager.HMDMounted -= OnHMDMounted;
            OVRManager.HMDUnmounted -= OnHMDUnmounted;

            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            switch (CurrentState)
            {
                case GameState.Countdown:
                    UpdateCountdown();
                    break;
                case GameState.Playing:
                    SessionTime += Time.deltaTime;
                    break;
            }

            // Pause via menu button (Quest)
            if (CurrentState == GameState.Playing && OVRInput.GetDown(OVRInput.Button.Start))
            {
                PauseGame();
            }
            else if (CurrentState == GameState.Paused && OVRInput.GetDown(OVRInput.Button.Start))
            {
                ResumeGame();
            }
        }

        /// <summary>
        /// Start a new game session. Called from menu or restart.
        /// </summary>
        public void StartGame()
        {
            SessionTime = 0f;
            CountdownTimer = countdownDuration;

            if (scoreManager != null) scoreManager.ResetScore();
            if (lumosManager != null) lumosManager.ResetLumos();
            if (difficultyManager != null) difficultyManager.ResetDifficulty();

            SetState(GameState.Countdown);
        }

        public void PauseGame()
        {
            if (CurrentState != GameState.Playing) return;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void TriggerGameOver()
        {
            if (CurrentState != GameState.Playing) return;
            Time.timeScale = 1f;
            SetState(GameState.GameOver);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            SetState(GameState.MainMenu);
            SceneManager.LoadScene("MainMenu");
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("GameArena");
        }

        private void UpdateCountdown()
        {
            CountdownTimer -= Time.deltaTime;
            OnCountdownTick?.Invoke(CountdownTimer);

            if (CountdownTimer <= 0f)
            {
                CountdownTimer = 0f;
                SetState(GameState.Playing);
            }
        }

        private void SetState(GameState newState)
        {
            if (CurrentState == newState) return;
            CurrentState = newState;
            OnGameStateChanged?.Invoke(newState);
            Debug.Log($"[GameManager] State changed to: {newState}");
        }

        private void OnHMDMounted()
        {
            if (CurrentState == GameState.Paused)
                ResumeGame();
        }

        private void OnHMDUnmounted()
        {
            if (CurrentState == GameState.Playing)
                PauseGame();
        }
    }
}
