using Arena.Cell;
using Core.Ammo;
using Core.Health;
using Core.Noise;
using Drones;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class BaseStatusView : MonoBehaviour
    {
        [SerializeField]
        private HealthController healthController;

        [SerializeField]
        private AmmoStorage ammoStorage;

        [SerializeField]
        private ThreatDirector threatDirector;

        [SerializeField]
        private DroneBay droneBay;

        [SerializeField]
        private TMP_Text statusText;

        private Button miningTargetButton;
        private TMP_Text miningTargetButtonText;

        private void Awake()
        {
            if (statusText == null)
                statusText = CreateStatusText();

            CreateMiningTargetButton();
        }

        private void OnEnable()
        {
            if (healthController == null)
            {
                Debug.LogError(
                    $"{nameof(BaseStatusView)} cannot find a " +
                    $"{nameof(HealthController)} in the scene.",
                    this);
                enabled = false;
                return;
            }

            healthController.HealthChanged += OnHealthChanged;

            if (ammoStorage != null)
                ammoStorage.Changed += OnAmmoChanged;

            if (threatDirector != null)
                threatDirector.ThreatChanged += OnThreatChanged;

            if (droneBay != null)
            {
                droneBay.StateChanged += Refresh;
                droneBay.MiningResourceChanged += OnMiningResourceChanged;
            }

            Refresh();
        }

        private void Start()
        {
            // Start runs after every scene object's Awake, which also makes
            // the initial frame robust against scene execution order.
            Refresh();
        }

        private void OnDisable()
        {
            if (healthController != null)
                healthController.HealthChanged -= OnHealthChanged;

            if (ammoStorage != null)
                ammoStorage.Changed -= OnAmmoChanged;

            if (threatDirector != null)
                threatDirector.ThreatChanged -= OnThreatChanged;

            if (droneBay != null)
            {
                droneBay.StateChanged -= Refresh;
                droneBay.MiningResourceChanged -= OnMiningResourceChanged;
            }
        }

        private void OnDestroy()
        {
            if (miningTargetButton != null)
                miningTargetButton.onClick.RemoveListener(OnMiningTargetClicked);
        }

        private void OnHealthChanged(int currentHealth) => Refresh();

        private void OnAmmoChanged(
            AmmoType type,
            int currentAmount,
            int capacity) => Refresh();

        private void OnThreatChanged(float totalThreat) => Refresh();

        private void OnMiningResourceChanged(ResourceType resourceType)
        {
            Refresh();
        }

        private void OnMiningTargetClicked()
        {
            droneBay?.CycleMiningResource();
        }

        private void Refresh()
        {
            if (healthController == null || statusText == null)
                return;

            int shells = ammoStorage?.GetAmount(AmmoType.CannonShell) ?? 0;
            int shellCapacity =
                ammoStorage?.GetCapacity(AmmoType.CannonShell) ?? 0;
            float threat = threatDirector?.TotalThreat ?? 0f;
            float vibration = threatDirector?.CurrentNoise ?? 0f;
            int activeDrones = droneBay?.ActiveDroneCount ?? 0;
            int pendingDrones = droneBay?.PendingOrderCount ?? 0;
            int maximumDrones = droneBay?.MaximumActiveDrones ?? 0;
            int miningDroneCost =
                droneBay?.GetMetalCost(DroneType.Mining) ?? 0;
            int explosiveDroneCost =
                droneBay?.GetMetalCost(DroneType.Explosive) ?? 0;
            float miningDuration =
                droneBay?.GetProductionDuration(DroneType.Mining) ?? 0f;
            float explosiveDuration =
                droneBay?.GetProductionDuration(DroneType.Explosive) ?? 0f;

            string production = droneBay?.CurrentProductionType is DroneType type
                ? $"{type.ToString().ToUpperInvariant()} " +
                  $"{droneBay.ProductionProgress01 * 100f:0}%"
                : "IDLE";

            statusText.text =
                "<color=#68E0CE><b>MOBILE BASE</b></color>\n" +
                $"INTEGRITY   {healthController.CurrentHealth,3} / " +
                $"{healthController.MaxHealth}\n" +
                $"SHELLS      {shells,3} / {shellCapacity}\n" +
                $"DRONES      {activeDrones,3} / {maximumDrones}" +
                $"   QUEUED {pendingDrones}\n" +
                $"DRONE BAY   {production}\n" +
                $"THREAT      {threat,5:0.0}\n" +
                $"VIBRATION   {vibration,5:0.0}\n" +
                $"<color=#86E6D5>[1] MINER {miningDroneCost}M/" +
                $"{miningDuration:0.#}S</color>   " +
                $"<color=#FF9A3D>[2] BOMBER {explosiveDroneCost}M/" +
                $"{explosiveDuration:0.#}S</color>";

            RefreshMiningTargetButton();
        }

        private TMP_Text CreateStatusText()
        {
            var textObject = new GameObject(
                "Base Status Text",
                typeof(RectTransform));
            textObject.layer = gameObject.layer;
            textObject.transform.SetParent(transform, false);

            var rectTransform = (RectTransform)textObject.transform;
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = new Vector2(16f, 60f);
            rectTransform.offsetMax = new Vector2(-16f, -12f);

            var text = textObject.AddComponent<TextMeshProUGUI>();
            ConfigureText(text, 22f, TextAlignmentOptions.TopLeft);
            return text;
        }

        private void CreateMiningTargetButton()
        {
            var buttonObject = new GameObject(
                "Mining Target Button",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button));
            buttonObject.layer = gameObject.layer;
            buttonObject.transform.SetParent(transform, false);

            var rectTransform = (RectTransform)buttonObject.transform;
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.zero;
            rectTransform.pivot = Vector2.zero;
            rectTransform.anchoredPosition = new Vector2(16f, 12f);
            rectTransform.sizeDelta = new Vector2(310f, 36f);

            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.08f, 0.15f, 0.18f, 0.96f);

            miningTargetButton = buttonObject.GetComponent<Button>();
            miningTargetButton.targetGraphic = image;
            miningTargetButton.onClick.AddListener(OnMiningTargetClicked);

            var labelObject = new GameObject(
                "Label",
                typeof(RectTransform));
            labelObject.layer = gameObject.layer;
            labelObject.transform.SetParent(buttonObject.transform, false);

            var labelRect = (RectTransform)labelObject.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            miningTargetButtonText =
                labelObject.AddComponent<TextMeshProUGUI>();
            ConfigureText(
                miningTargetButtonText,
                18f,
                TextAlignmentOptions.Center);
        }

        private void RefreshMiningTargetButton()
        {
            if (miningTargetButtonText == null)
                return;

            ResourceType selected =
                droneBay?.SelectedMiningResource ?? ResourceType.Metal;
            miningTargetButtonText.text =
                $"[3] MINING TARGET: {selected.GetDisplayName().ToUpperInvariant()}";
        }

        private static void ConfigureText(
            TMP_Text text,
            float fontSize,
            TextAlignmentOptions alignment)
        {
            text.font = TMP_Settings.defaultFontAsset != null
                ? TMP_Settings.defaultFontAsset
                : Resources.Load<TMP_FontAsset>(
                    "Fonts & Materials/LiberationSans SDF");
            text.fontSize = fontSize;
            text.color = new Color(0.84f, 0.89f, 0.91f);
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
        }
    }
}
