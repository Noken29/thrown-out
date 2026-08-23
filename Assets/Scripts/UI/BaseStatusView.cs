using Core.Health;
using TMPro;
using UnityEngine;

namespace UI
{
    public sealed class BaseStatusView : MonoBehaviour
    {
        [SerializeField]
        private HealthController healthController;

        [SerializeField]
        private TMP_Text statusText;

        private void Awake()
        {
            if (healthController == null)
                healthController = FindAnyObjectByType<HealthController>();

            if (statusText == null)
                statusText = CreateStatusText();
        }

        private void OnEnable()
        {
            if (healthController == null)
            {
                Debug.LogError(
                    $"{nameof(BaseStatusView)} cannot find a {nameof(HealthController)} in the scene.",
                    this);
                enabled = false;
                return;
            }

            healthController.HealthChanged += OnHealthChanged;
            Refresh();
        }

        private void OnDisable()
        {
            if (healthController != null)
                healthController.HealthChanged -= OnHealthChanged;
        }

        private void OnHealthChanged(int currentHealth)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (healthController == null || statusText == null)
                return;

            statusText.text =
                "<color=#68E0CE><b>MOBILE BASE</b></color>\n" +
                $"INTEGRITY   {healthController.RemainingHealthAmount,3} / " +
                $"{healthController.initialHealthAmount}";
        }

        private TMP_Text CreateStatusText()
        {
            var textObject = new GameObject("Base Status Text", typeof(RectTransform));
            textObject.layer = gameObject.layer;
            textObject.transform.SetParent(transform, false);

            var rectTransform = (RectTransform)textObject.transform;
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = new Vector2(16f, 12f);
            rectTransform.offsetMax = new Vector2(-16f, -12f);

            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset != null
                ? TMP_Settings.defaultFontAsset
                : Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            text.fontSize = 22f;
            text.color = new Color(0.84f, 0.89f, 0.91f);
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;

            return text;
        }
    }
}
