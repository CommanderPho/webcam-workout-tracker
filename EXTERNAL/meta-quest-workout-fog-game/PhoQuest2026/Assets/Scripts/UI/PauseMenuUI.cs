using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Lumos.UI
{
    /// <summary>Pause menu with resume and quit options.</summary>
    public class PauseMenuUI : MonoBehaviour
    {
        private Canvas pauseCanvas;
        private void Start()
        {
            var gm = Core.GameManager.Instance;
            if (gm != null) gm.OnGameStateChanged += OnStateChanged;
            CreatePauseUI();
            pauseCanvas.gameObject.SetActive(false);
        }
        private void OnDestroy()
        {
            var gm = Core.GameManager.Instance;
            if (gm != null) gm.OnGameStateChanged -= OnStateChanged;
        }
        private void OnStateChanged(Core.GameManager.GameState s)
        {
            pauseCanvas.gameObject.SetActive(s == Core.GameManager.GameState.Paused);
        }
        private void CreatePauseUI()
        {
            var co = new GameObject("PauseCanvas"); co.transform.SetParent(transform);
            pauseCanvas = co.AddComponent<Canvas>(); pauseCanvas.renderMode = RenderMode.WorldSpace;
            co.AddComponent<CanvasScaler>();
            var crt = co.GetComponent<RectTransform>(); crt.sizeDelta = new Vector2(300, 200);
            crt.localScale = Vector3.one * 0.003f; co.transform.localPosition = new Vector3(0, 1.5f, 1.5f);
            var bg = co.AddComponent<Image>(); bg.color = new Color(0.05f, 0.02f, 0.1f, 0.85f);

            // Title
            var to = new GameObject("Title"); to.transform.SetParent(co.transform);
            var trt = to.AddComponent<RectTransform>(); trt.anchoredPosition = new Vector2(0, 60); trt.sizeDelta = new Vector2(280, 40);
            var t = to.AddComponent<TextMeshProUGUI>(); t.text = "PAUSED"; t.fontSize = 32;
            t.alignment = TextAlignmentOptions.Center; t.color = Color.white;

            MakeBtn(co.transform, "Resume", new Vector2(0, 0), "RESUME", () => Core.GameManager.Instance?.ResumeGame());
            MakeBtn(co.transform, "Quit", new Vector2(0, -50), "QUIT", () => Core.GameManager.Instance?.ReturnToMainMenu());
        }
        private void MakeBtn(Transform p, string n, Vector2 pos, string txt, UnityEngine.Events.UnityAction a)
        {
            var o = new GameObject(n); o.transform.SetParent(p);
            var rt = o.AddComponent<RectTransform>(); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(150, 40);
            o.AddComponent<Image>().color = new Color(0.2f, 0.1f, 0.3f, 0.9f);
            o.AddComponent<Button>().onClick.AddListener(a);
            var to = new GameObject("T"); to.transform.SetParent(o.transform);
            var trt = to.AddComponent<RectTransform>(); trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.sizeDelta = Vector2.zero;
            var t = to.AddComponent<TextMeshProUGUI>(); t.text = txt; t.fontSize = 18;
            t.alignment = TextAlignmentOptions.Center; t.color = new Color(1f, 0.9f, 0.4f);
        }
    }
}
