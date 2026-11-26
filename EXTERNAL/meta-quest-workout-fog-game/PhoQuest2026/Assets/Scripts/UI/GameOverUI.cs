using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Lumos.UI
{
    /// <summary>Game over screen showing final stats.</summary>
    public class GameOverUI : MonoBehaviour
    {
        [SerializeField] private Canvas gameOverCanvas;
        [SerializeField] private TextMeshProUGUI finalScoreText;
        [SerializeField] private TextMeshProUGUI finalRepsText;
        [SerializeField] private TextMeshProUGUI finalTimeText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;

        private void Start()
        {
            var gm = Core.GameManager.Instance;
            if (gm != null) gm.OnGameStateChanged += OnStateChanged;
            if (gameOverCanvas == null) CreateGameOverUI();
            gameOverCanvas.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            var gm = Core.GameManager.Instance;
            if (gm != null) gm.OnGameStateChanged -= OnStateChanged;
        }

        private void OnStateChanged(Core.GameManager.GameState state)
        {
            if (state == Core.GameManager.GameState.GameOver) Show();
            else gameOverCanvas.gameObject.SetActive(false);
        }

        private void Show()
        {
            gameOverCanvas.gameObject.SetActive(true);
            var sm = Core.ScoreManager.Instance;
            var gm = Core.GameManager.Instance;
            if (sm != null) { finalScoreText.text = $"SCORE: {sm.TotalScore:N0}"; finalRepsText.text = $"REPS: {sm.TotalReps}"; }
            if (gm != null) { int m = (int)(gm.SessionTime / 60); int s = (int)(gm.SessionTime % 60); finalTimeText.text = $"TIME: {m:D2}:{s:D2}"; }
        }

        private void CreateGameOverUI()
        {
            GameObject co = new GameObject("GameOverCanvas");
            co.transform.SetParent(transform);
            gameOverCanvas = co.AddComponent<Canvas>();
            gameOverCanvas.renderMode = RenderMode.WorldSpace;
            co.AddComponent<CanvasScaler>();
            RectTransform crt = co.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(400, 300);
            crt.localScale = Vector3.one * 0.003f;
            co.transform.localPosition = new Vector3(0, 1.5f, 1.5f);

            // Dark background
            Image bg = co.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.02f, 0.1f, 0.9f);

            finalScoreText = MakeText(co.transform, "Score", new Vector2(0, 60), "SCORE: 0", 28);
            finalRepsText = MakeText(co.transform, "Reps", new Vector2(0, 20), "REPS: 0", 20);
            finalTimeText = MakeText(co.transform, "Time", new Vector2(0, -10), "TIME: 00:00", 18);

            MakeText(co.transform, "Title", new Vector2(0, 100), "DARKNESS PREVAILS", 32, new Color(0.8f, 0.1f, 0.1f));

            restartButton = MakeButton(co.transform, "Restart", new Vector2(-60, -70), "AGAIN", () => Core.GameManager.Instance?.RestartGame());
            menuButton = MakeButton(co.transform, "Menu", new Vector2(60, -70), "QUIT", () => Core.GameManager.Instance?.ReturnToMainMenu());
        }

        private TextMeshProUGUI MakeText(Transform p, string n, Vector2 pos, string txt, int sz, Color? c = null)
        {
            var o = new GameObject(n); o.transform.SetParent(p);
            var rt = o.AddComponent<RectTransform>(); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(380, 40);
            var t = o.AddComponent<TextMeshProUGUI>(); t.text = txt; t.fontSize = sz;
            t.alignment = TextAlignmentOptions.Center; t.color = c ?? Color.white; return t;
        }

        private Button MakeButton(Transform p, string n, Vector2 pos, string txt, UnityEngine.Events.UnityAction action)
        {
            var o = new GameObject(n); o.transform.SetParent(p);
            var rt = o.AddComponent<RectTransform>(); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(100, 40);
            var img = o.AddComponent<Image>(); img.color = new Color(0.2f, 0.1f, 0.3f, 0.9f);
            var btn = o.AddComponent<Button>(); btn.onClick.AddListener(action);
            var to = new GameObject("Text"); to.transform.SetParent(o.transform);
            var trt = to.AddComponent<RectTransform>(); trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.sizeDelta = Vector2.zero;
            var t = to.AddComponent<TextMeshProUGUI>(); t.text = txt; t.fontSize = 16; t.alignment = TextAlignmentOptions.Center; t.color = new Color(1f, 0.9f, 0.4f);
            return btn;
        }
    }
}
