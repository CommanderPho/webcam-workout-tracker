using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Lumos.Player
{
    /// <summary>
    /// World-space HUD attached to the player's left wrist (watch-style).
    /// Displays score, combo, HP bar, timer, and exercise prompts.
    /// </summary>
    public class PlayerHUD : MonoBehaviour
    {
        [Header("HUD Attachment")]
        [SerializeField] private Transform leftWristAnchor;
        [SerializeField] private Vector3 wristOffset = new Vector3(0f, 0.05f, 0.08f);
        [SerializeField] private Vector3 wristRotation = new Vector3(-30f, 0f, 0f);

        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI comboText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI repCountText;
        [SerializeField] private Image healthBar;
        [SerializeField] private Image lumosBar;
        [SerializeField] private TextMeshProUGUI statusText;

        [Header("Colors")]
        [SerializeField] private Color comboBaseColor = Color.white;
        [SerializeField] private Color comboHighColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] private Color healthHighColor = new Color(0.2f, 0.9f, 0.3f);
        [SerializeField] private Color healthLowColor = new Color(0.9f, 0.15f, 0.1f);

        private Canvas hudCanvas;
        private Core.ScoreManager scoreManager;
        private Core.LumosManager lumosManager;
        private PlayerHealth playerHealth;
        private float comboScaleTimer;

        private void Start()
        {
            // Auto-find wrist anchor
            if (leftWristAnchor == null)
            {
                var rig = FindObjectOfType<OVRCameraRig>();
                if (rig != null)
                    leftWristAnchor = rig.leftHandAnchor;
            }

            // Create HUD canvas if not pre-built
            if (hudCanvas == null)
            {
                CreateHUDCanvas();
            }

            // Subscribe to events
            scoreManager = Core.ScoreManager.Instance;
            lumosManager = Core.LumosManager.Instance;
            playerHealth = PlayerHealth.Instance;

            if (scoreManager != null)
            {
                scoreManager.OnScoreChanged += UpdateScore;
                scoreManager.OnComboChanged += UpdateCombo;
            }

            if (lumosManager != null)
                lumosManager.OnLumosChanged += UpdateLumosBar;

            if (playerHealth != null)
                playerHealth.OnHealthChanged += UpdateHealthBar;
        }

        private void OnDestroy()
        {
            if (scoreManager != null)
            {
                scoreManager.OnScoreChanged -= UpdateScore;
                scoreManager.OnComboChanged -= UpdateCombo;
            }
            if (lumosManager != null)
                lumosManager.OnLumosChanged -= UpdateLumosBar;
            if (playerHealth != null)
                playerHealth.OnHealthChanged -= UpdateHealthBar;
        }

        private void LateUpdate()
        {
            // Attach to wrist
            if (leftWristAnchor != null && hudCanvas != null)
            {
                hudCanvas.transform.position = leftWristAnchor.position +
                    leftWristAnchor.TransformDirection(wristOffset);
                hudCanvas.transform.rotation = leftWristAnchor.rotation *
                    Quaternion.Euler(wristRotation);
            }

            // Update timer
            UpdateTimer();

            // Animate combo scale
            if (comboScaleTimer > 0f)
            {
                comboScaleTimer -= Time.deltaTime * 3f;
                float scale = 1f + comboScaleTimer * 0.3f;
                if (comboText != null)
                    comboText.transform.localScale = Vector3.one * scale;
            }
        }

        private void UpdateScore(int score)
        {
            if (scoreText != null)
                scoreText.text = score.ToString("N0");
        }

        private void UpdateCombo(int combo, float multiplier)
        {
            if (comboText == null) return;

            if (combo > 0)
            {
                comboText.text = $"x{multiplier:F0}\n{combo} COMBO";
                comboText.color = Color.Lerp(comboBaseColor, comboHighColor, multiplier / 8f);
                comboScaleTimer = 1f;
            }
            else
            {
                comboText.text = "";
            }

            if (repCountText != null && scoreManager != null)
                repCountText.text = $"REPS: {scoreManager.TotalReps}";
        }

        private void UpdateHealthBar(float normalized)
        {
            if (healthBar != null)
            {
                healthBar.fillAmount = normalized;
                healthBar.color = Color.Lerp(healthLowColor, healthHighColor, normalized);
            }
        }

        private void UpdateLumosBar(float normalized)
        {
            if (lumosBar != null)
            {
                lumosBar.fillAmount = normalized;
            }
        }

        private void UpdateTimer()
        {
            if (timerText == null) return;
            if (Core.GameManager.Instance == null) return;

            float time = Core.GameManager.Instance.SessionTime;
            int minutes = (int)(time / 60);
            int seconds = (int)(time % 60);
            timerText.text = $"{minutes:D2}:{seconds:D2}";
        }

        public void ShowStatus(string message, float duration = 2f)
        {
            if (statusText != null)
            {
                statusText.text = message;
                CancelInvoke(nameof(ClearStatus));
                Invoke(nameof(ClearStatus), duration);
            }
        }

        private void ClearStatus()
        {
            if (statusText != null)
                statusText.text = "";
        }

        #region Procedural HUD Creation

        private void CreateHUDCanvas()
        {
            GameObject canvasObj = new GameObject("WristHUD");
            canvasObj.transform.SetParent(transform);

            hudCanvas = canvasObj.AddComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.WorldSpace;

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10f;

            canvasObj.AddComponent<GraphicRaycaster>();

            RectTransform rt = hudCanvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(200, 150);
            rt.localScale = Vector3.one * 0.001f; // Scale down for world space

            // Background panel
            GameObject bg = CreateUIElement("Background", canvasObj.transform);
            Image bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.05f, 0.15f, 0.8f);
            RectTransform bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;

            // Score text
            scoreText = CreateTextElement("Score", canvasObj.transform,
                new Vector2(0, 50), "0", 24, TextAlignmentOptions.Center);

            // Combo text
            comboText = CreateTextElement("Combo", canvasObj.transform,
                new Vector2(0, 20), "", 16, TextAlignmentOptions.Center);

            // Timer
            timerText = CreateTextElement("Timer", canvasObj.transform,
                new Vector2(0, -15), "00:00", 14, TextAlignmentOptions.Center);

            // Rep count
            repCountText = CreateTextElement("Reps", canvasObj.transform,
                new Vector2(0, -35), "REPS: 0", 12, TextAlignmentOptions.Center);

            // Health bar
            healthBar = CreateBarElement("HealthBar", canvasObj.transform,
                new Vector2(0, -55), healthHighColor);

            // Lumos bar
            lumosBar = CreateBarElement("LumosBar", canvasObj.transform,
                new Vector2(0, -65), new Color(1f, 0.85f, 0.3f));

            // Status text
            statusText = CreateTextElement("Status", canvasObj.transform,
                new Vector2(0, -85), "", 10, TextAlignmentOptions.Center);
        }

        private GameObject CreateUIElement(string name, Transform parent)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent);
            obj.AddComponent<RectTransform>();
            return obj;
        }

        private TextMeshProUGUI CreateTextElement(string name, Transform parent,
            Vector2 position, string defaultText, int fontSize, TextAlignmentOptions alignment)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent);

            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(180, 30);

            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = defaultText;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = Color.white;

            return tmp;
        }

        private Image CreateBarElement(string name, Transform parent, Vector2 position, Color color)
        {
            // Background
            GameObject bgObj = new GameObject($"{name}_BG");
            bgObj.transform.SetParent(parent);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchoredPosition = position;
            bgRt.sizeDelta = new Vector2(160, 8);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.1f, 0.1f, 0.1f, 0.5f);

            // Fill
            GameObject fillObj = new GameObject($"{name}_Fill");
            fillObj.transform.SetParent(bgObj.transform);
            RectTransform fillRt = fillObj.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.sizeDelta = Vector2.zero;
            fillRt.anchoredPosition = Vector2.zero;

            Image fill = fillObj.AddComponent<Image>();
            fill.color = color;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 1f;

            return fill;
        }

        #endregion
    }
}
