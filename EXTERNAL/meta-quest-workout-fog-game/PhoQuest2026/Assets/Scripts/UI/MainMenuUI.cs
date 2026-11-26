using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

namespace Lumos.UI
{
    /// <summary>
    /// Main menu UI controller. World-space menu in a dark misty environment.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private Button startButton;
        [SerializeField] private TextMeshProUGUI titleText;

        private void Start()
        {
            if (startButton == null) CreateMenu();
            if (startButton != null)
                startButton.onClick.AddListener(OnStartClicked);
        }

        private void OnStartClicked()
        {
            SceneManager.LoadScene("GameArena");
        }

        private void CreateMenu()
        {
            GameObject canvasObj = new GameObject("MenuCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();

            RectTransform crt = canvas.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(400, 300);
            crt.localScale = Vector3.one * 0.005f;
            canvasObj.transform.position = new Vector3(0, 1.5f, 2f);

            // Title
            GameObject titleObj = new GameObject("Title");
            titleObj.transform.SetParent(canvasObj.transform);
            RectTransform trt = titleObj.AddComponent<RectTransform>();
            trt.anchoredPosition = new Vector2(0, 80);
            trt.sizeDelta = new Vector2(380, 80);
            titleText = titleObj.AddComponent<TextMeshProUGUI>();
            titleText.text = "LUMOS";
            titleText.fontSize = 64;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = new Color(1f, 0.85f, 0.3f);

            // Subtitle
            GameObject subObj = new GameObject("Subtitle");
            subObj.transform.SetParent(canvasObj.transform);
            RectTransform srt = subObj.AddComponent<RectTransform>();
            srt.anchoredPosition = new Vector2(0, 30);
            srt.sizeDelta = new Vector2(380, 40);
            var sub = subObj.AddComponent<TextMeshProUGUI>();
            sub.text = "Ward off the darkness";
            sub.fontSize = 18;
            sub.alignment = TextAlignmentOptions.Center;
            sub.color = Color.gray;

            // Start button
            GameObject btnObj = new GameObject("StartButton");
            btnObj.transform.SetParent(canvasObj.transform);
            RectTransform brt = btnObj.AddComponent<RectTransform>();
            brt.anchoredPosition = new Vector2(0, -40);
            brt.sizeDelta = new Vector2(200, 50);
            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.color = new Color(0.2f, 0.15f, 0.4f, 0.9f);
            startButton = btnObj.AddComponent<Button>();

            GameObject btnText = new GameObject("Text");
            btnText.transform.SetParent(btnObj.transform);
            RectTransform btrt = btnText.AddComponent<RectTransform>();
            btrt.anchorMin = Vector2.zero; btrt.anchorMax = Vector2.one;
            btrt.sizeDelta = Vector2.zero;
            var tmp = btnText.AddComponent<TextMeshProUGUI>();
            tmp.text = "BEGIN RITUAL";
            tmp.fontSize = 22;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.9f, 0.4f);
        }
    }
}
