using Arena.Cell;
using Balance;
using Core.Ammo;
using Core.Health;
using Core.Noise;
using Drones;
using Enemies;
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
        private EnemySpawner enemySpawner;

        [SerializeField]
        private TMP_Text statusText;

        private Button miningTargetButton;
        private TMP_Text miningTargetButtonText;
        private Button miningRecallButton;
        private TMP_Text miningRecallButtonText;

        private void Awake()
        {
            if (enemySpawner == null)
                enemySpawner = FindAnyObjectByType<EnemySpawner>();

            if (statusText == null)
                statusText = CreateStatusText();

            CreateMiningTargetButton();
            CreateMiningRecallButton();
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

            if (enemySpawner != null)
                enemySpawner.WaveStateChanged += Refresh;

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

            if (enemySpawner != null)
                enemySpawner.WaveStateChanged -= Refresh;
        }

        private void OnDestroy()
        {
            if (miningTargetButton != null)
                miningTargetButton.onClick.RemoveListener(OnMiningTargetClicked);

            if (miningRecallButton != null)
                miningRecallButton.onClick.RemoveListener(OnMiningRecallClicked);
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

        private void OnMiningRecallClicked()
        {
            droneBay?.ToggleMiningDroneRecall();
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
            int miningDroneEcholithCost =
                droneBay?.GetResourceCost(
                    DroneType.Mining,
                    ResourceType.Echolith) ?? 0;
            int explosiveDroneCost =
                droneBay?.GetMetalCost(DroneType.Explosive) ?? 0;
            int explosiveDroneEcholithCost =
                droneBay?.GetResourceCost(
                    DroneType.Explosive,
                    ResourceType.Echolith) ?? 0;
            float miningDuration =
                droneBay?.GetProductionDuration(DroneType.Mining) ?? 0f;
            float explosiveDuration =
                droneBay?.GetProductionDuration(DroneType.Explosive) ?? 0f;
            EconomyBalance economy = GameBalanceConfig.Current.Economy;

            string production = droneBay?.CurrentProductionType is DroneType type
                ? $"{type.ToString().ToUpperInvariant()} " +
                  $"{droneBay.ProductionProgress01 * 100f:0}%"
                : "IDLE";

            string waveStatus = GetWaveStatus();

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
                $"{waveStatus}\n" +
                $"<color=#86E6D5>[1] MINER {miningDroneCost}M+" +
                $"{miningDroneEcholithCost}E/" +
                $"{miningDuration:0.#}S</color>   " +
                $"<color=#FF9A3D>[2] BOMBER {explosiveDroneCost}M+" +
                $"{explosiveDroneEcholithCost}E/" +
                $"{explosiveDuration:0.#}S</color>\n" +
                $"<color=#9FE870>[5] REPAIR +" +
                $"{economy.baseRepairHealthAmount}HP " +
                $"{economy.baseRepairMetalCost}M+" +
                $"{economy.baseRepairEcholithCost}E</color>";

            RefreshMiningTargetButton();
            RefreshMiningRecallButton();
        }

        private string GetWaveStatus()
        {
            if (enemySpawner == null)
                return "NEXT WAVE   --";

            if (enemySpawner.IsSpawningWave)
            {
                string activeDirection = EnemySpawner.GetDirectionLabel(
                    enemySpawner.ActiveDirection);
                return $"<color=#FF6B57>WAVE {enemySpawner.WaveNumber:00}" +
                       $"   {activeDirection}   " +
                       $"{enemySpawner.EnemiesRemainingInWave} INBOUND</color>";
            }

            string direction = EnemySpawner.GetDirectionLabel(
                enemySpawner.UpcomingDirection);
            return $"NEXT WAVE   {direction}   " +
                   $"x{enemySpawner.ExpectedEnemyCount}   " +
                   $"{enemySpawner.TimeUntilNextWave:0.0}S";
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
            rectTransform.offsetMin = new Vector2(16f, 100f);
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
            rectTransform.anchorMin = new Vector2(0f, 0f);
            rectTransform.anchorMax = new Vector2(1f, 0f);
            rectTransform.pivot = new Vector2(0.5f, 0f);
            rectTransform.anchoredPosition = new Vector2(0f, 12f);
            rectTransform.sizeDelta = new Vector2(-32f, 36f);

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
                $"[3] MINING PRIORITY: {selected.GetDisplayName().ToUpperInvariant()}";
        }

        private void CreateMiningRecallButton()
        {
            var buttonObject = new GameObject(
                "Mining Recall Button",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button));
            buttonObject.layer = gameObject.layer;
            buttonObject.transform.SetParent(transform, false);

            var rectTransform = (RectTransform)buttonObject.transform;
            rectTransform.anchorMin = new Vector2(0f, 0f);
            rectTransform.anchorMax = new Vector2(1f, 0f);
            rectTransform.pivot = new Vector2(0.5f, 0f);
            rectTransform.anchoredPosition = new Vector2(0f, 52f);
            rectTransform.sizeDelta = new Vector2(-32f, 36f);

            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.08f, 0.15f, 0.18f, 0.96f);

            miningRecallButton = buttonObject.GetComponent<Button>();
            miningRecallButton.targetGraphic = image;
            miningRecallButton.onClick.AddListener(OnMiningRecallClicked);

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

            miningRecallButtonText =
                labelObject.AddComponent<TextMeshProUGUI>();
            ConfigureText(
                miningRecallButtonText,
                18f,
                TextAlignmentOptions.Center);
        }

        private void RefreshMiningRecallButton()
        {
            if (miningRecallButtonText == null || miningRecallButton == null)
                return;

            bool recalled = droneBay?.MiningDronesRecalled ?? false;
            miningRecallButton.interactable = droneBay != null;
            miningRecallButtonText.text = recalled
                ? "[4] MINING DRONES: RECALLED"
                : "[4] MINING DRONES: ACTIVE";

            if (miningRecallButton.targetGraphic is Image image)
            {
                image.color = recalled
                    ? new Color(0.28f, 0.13f, 0.08f, 0.96f)
                    : new Color(0.08f, 0.15f, 0.18f, 0.96f);
            }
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
