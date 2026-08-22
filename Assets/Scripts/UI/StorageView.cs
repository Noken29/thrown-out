using Arena.Cell;
using Core;
using Core.Health;
using TMPro;
using UnityEngine;

namespace UI
{
    public sealed class StorageView : MonoBehaviour
    {
        [SerializeField]
        private ResourceStorage resourceStorage;

        [SerializeField] 
        private HealthController healthController;

        [SerializeField]
        private TMP_Text storageText;
        
        [SerializeField]
        private TMP_Text healthText;

        private void Awake()
        {
            if (resourceStorage == null)
                resourceStorage = FindFirstObjectByType<ResourceStorage>();

            if (storageText == null)
                storageText = CreateStorageText();
            
            if (healthText == null)
                healthText = CreateHealthText();
        }

        private void OnEnable()
        {
            if (resourceStorage == null)
            {
                Debug.LogError(
                    $"{nameof(StorageView)} cannot find a {nameof(ResourceStorage)} in the scene.",
                    this);
                enabled = false;
                return;
            }

            if (healthController == null)
            {
                Debug.LogError(
                    $"{nameof(StorageView)} cannot find a {nameof(HealthController)} in the scene.",
                    this);
                enabled = false;
                return;
            }

            resourceStorage.Changed += OnStorageChanged;
            healthController.HealthChanged += HealthChanged;
            // Refresh();
            HealthChanged(healthController.initialHealthAmount);
        }

        private void HealthChanged(int amount)
        {
            if (healthController == null || healthText == null)
                return;

            healthText.text =
                "<color=#68E0CE><b>STORAGE</b></color>\n" +
                $"HELATH      {amount,3} / {healthController.initialHealthAmount}";
        }

        private void OnDisable()
        {
            if (resourceStorage != null)
                resourceStorage.Changed -= OnStorageChanged;
        }

        private void OnStorageChanged(
            ResourceType resourceType,
            int currentAmount,
            int capacity)
        {
            //Refresh();
        }

        private void Refresh()
        {
            if (resourceStorage == null || storageText == null)
                return;

            int metal = resourceStorage.GetAmount(ResourceType.Metal);
            int metalCapacity = resourceStorage.GetCapacity(ResourceType.Metal);
            int echolith = resourceStorage.GetAmount(ResourceType.Echolith);
            int echolithCapacity = resourceStorage.GetCapacity(ResourceType.Echolith);

            storageText.text =
                "<color=#68E0CE><b>STORAGE</b></color>\n" +
                $"METAL      {metal,3} / {metalCapacity}\n" +
                $"ECHOLITH   {echolith,3} / {echolithCapacity}";
        }

        private TMP_Text CreateStorageText()
        {
            var textObject = new GameObject("Storage Text", typeof(RectTransform));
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
            text.fontSize = 24f;
            text.color = new Color(0.84f, 0.89f, 0.91f);
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;

            return text;
        }

        private TMP_Text CreateHealthText()
        {
            var textObject = new GameObject("Storage Text", typeof(RectTransform));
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
            text.fontSize = 24f;
            text.color = new Color(0.84f, 0.89f, 0.91f);
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;

            return text;
        }
    }
}
