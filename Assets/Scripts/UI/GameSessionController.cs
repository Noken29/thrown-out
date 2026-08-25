using Arena.Cell;
using Balance;
using Core;
using Core.Health;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public sealed class GameSessionController : MonoBehaviour
    {
        [SerializeField]
        private HealthController baseHealth;

        [SerializeField]
        private ResourceStorage baseStorage;

        private GameObject resultOverlay;
        private TMP_Text resultTitle;
        private TMP_Text resultDetails;
        private Button restartButton;
        private SessionResult result;
        private bool isRestarting;

        public int EcholithQuota => Mathf.Max(
            1,
            GameBalanceConfig.Current.Objective.echolithQuota);
        public bool IsFinished => result != SessionResult.Running;

        private void Awake()
        {
            Time.timeScale = 1f;

            if (baseHealth == null || baseStorage == null)
            {
                Debug.LogError(
                    $"{nameof(GameSessionController)} needs base health " +
                    "and storage references.",
                    this);
                enabled = false;
                return;
            }

            EnsureUiInput();
            CreateResultOverlay();
        }

        private void OnEnable()
        {
            if (baseHealth == null || baseStorage == null)
                return;

            baseHealth.Dead += HandleDefeat;
            baseStorage.Changed += HandleStorageChanged;
            CheckVictory();
        }

        private void Update()
        {
            if (!IsFinished || isRestarting)
                return;

            Keyboard keyboard = Keyboard.current;

            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                RestartScene();
        }

        private void OnDisable()
        {
            if (baseHealth != null)
                baseHealth.Dead -= HandleDefeat;

            if (baseStorage != null)
                baseStorage.Changed -= HandleStorageChanged;
        }

        private void OnDestroy()
        {
            if (restartButton != null)
                restartButton.onClick.RemoveListener(RestartScene);

            if (IsFinished)
                Time.timeScale = 1f;
        }

        private void HandleDefeat()
        {
            Finish(SessionResult.Defeat);
        }

        private void HandleStorageChanged(
            ResourceType type,
            int currentAmount,
            int capacity)
        {
            if (type == ResourceType.Echolith)
                CheckVictory();
        }

        private void CheckVictory()
        {
            if (IsFinished || baseHealth.IsDead)
                return;

            if (baseStorage.GetAmount(ResourceType.Echolith) >= EcholithQuota)
                Finish(SessionResult.Victory);
        }

        private void Finish(SessionResult sessionResult)
        {
            if (IsFinished)
                return;

            result = sessionResult;
            int echolith = baseStorage.GetAmount(ResourceType.Echolith);

            if (sessionResult == SessionResult.Victory)
            {
                resultTitle.text = "QUOTA COMPLETE";
                resultTitle.color = new Color(0.41f, 0.88f, 0.81f);
                resultDetails.text =
                    "ECHOLITH SECURED\n" +
                    $"{echolith} / {EcholithQuota}\n\n" +
                    "THE MINING GUILD HAS APPROVED EXTRACTION";
            }
            else
            {
                resultTitle.text = "BASE DESTROYED";
                resultTitle.color = new Color(1f, 0.36f, 0.29f);
                resultDetails.text =
                    "MISSION FAILED\n" +
                    $"ECHOLITH {echolith} / {EcholithQuota}";
            }

            resultOverlay.SetActive(true);
            Time.timeScale = 0f;
        }

        private void RestartScene()
        {
            if (isRestarting)
                return;

            isRestarting = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void EnsureUiInput()
        {
            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            if (EventSystem.current != null)
                return;

            var eventSystemObject = new GameObject(
                "EventSystem",
                typeof(EventSystem));
            DontDestroyOnLoad(eventSystemObject);

            InputSystemUIInputModule inputModule =
                eventSystemObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private void CreateResultOverlay()
        {
            resultOverlay = CreateImageObject(
                "Game Result Overlay",
                transform,
                new Color(0.008f, 0.014f, 0.022f, 0.9f));

            RectTransform overlayRect =
                (RectTransform)resultOverlay.transform;
            StretchToParent(overlayRect);

            GameObject panel = CreateImageObject(
                "Result Panel",
                overlayRect,
                new Color(0.035f, 0.059f, 0.078f, 0.98f));
            RectTransform panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(620f, 340f);

            resultTitle = CreateText(
                "Result Title",
                panelRect,
                42f,
                TextAlignmentOptions.Center);
            RectTransform titleRect = resultTitle.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -36f);
            titleRect.sizeDelta = new Vector2(-48f, 60f);

            resultDetails = CreateText(
                "Result Details",
                panelRect,
                23f,
                TextAlignmentOptions.Center);
            RectTransform detailsRect = resultDetails.rectTransform;
            detailsRect.anchorMin = new Vector2(0f, 0f);
            detailsRect.anchorMax = new Vector2(1f, 1f);
            detailsRect.offsetMin = new Vector2(40f, 98f);
            detailsRect.offsetMax = new Vector2(-40f, -112f);

            restartButton = CreateRestartButton(panelRect);
            resultOverlay.SetActive(false);
        }

        private Button CreateRestartButton(Transform parent)
        {
            GameObject buttonObject = CreateImageObject(
                "Restart Button",
                parent,
                new Color(0.08f, 0.25f, 0.28f, 1f));
            RectTransform buttonRect = (RectTransform)buttonObject.transform;
            buttonRect.anchorMin = new Vector2(0.5f, 0f);
            buttonRect.anchorMax = new Vector2(0.5f, 0f);
            buttonRect.pivot = new Vector2(0.5f, 0f);
            buttonRect.anchoredPosition = new Vector2(0f, 34f);
            buttonRect.sizeDelta = new Vector2(280f, 58f);

            Image image = buttonObject.GetComponent<Image>();
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(RestartScene);

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.75f, 1f, 0.95f);
            colors.pressedColor = new Color(0.55f, 0.8f, 0.76f);
            button.colors = colors;

            TMP_Text label = CreateText(
                "Restart Label",
                buttonRect,
                23f,
                TextAlignmentOptions.Center);
            StretchToParent(label.rectTransform);
            label.text = "RESTART  [R]";

            return button;
        }

        private GameObject CreateImageObject(
            string objectName,
            Transform parent,
            Color color)
        {
            var imageObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            imageObject.layer = gameObject.layer;
            imageObject.transform.SetParent(parent, false);
            imageObject.GetComponent<Image>().color = color;
            return imageObject;
        }

        private TMP_Text CreateText(
            string objectName,
            Transform parent,
            float fontSize,
            TextAlignmentOptions alignment)
        {
            var textObject = new GameObject(
                objectName,
                typeof(RectTransform));
            textObject.layer = gameObject.layer;
            textObject.transform.SetParent(parent, false);

            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset != null
                ? TMP_Settings.defaultFontAsset
                : Resources.Load<TMP_FontAsset>(
                    "Fonts & Materials/LiberationSans SDF");
            text.fontSize = fontSize;
            text.color = new Color(0.84f, 0.89f, 0.91f);
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        private static void StretchToParent(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        private enum SessionResult
        {
            Running,
            Victory,
            Defeat
        }
    }
}
