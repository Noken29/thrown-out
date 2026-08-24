using Core.Ammo;
using Core.Health;
using Core.Noise;
using Drones;
using TMPro;
using UnityEngine;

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

        private void Awake()
        {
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

            if (ammoStorage != null)
                ammoStorage.Changed += OnAmmoChanged;

            if (threatDirector != null)
                threatDirector.ThreatChanged += OnThreatChanged;

            if (droneBay != null)
                droneBay.ActiveCountChanged += OnDroneCountChanged;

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
                droneBay.ActiveCountChanged -= OnDroneCountChanged;
        }

        private void OnHealthChanged(int currentHealth)
        {
            Refresh();
        }

        private void OnAmmoChanged(AmmoType type, int currentAmount, int capacity)
        {
            Refresh();
        }

        private void OnThreatChanged(float totalThreat)
        {
            Refresh();
        }

        private void OnDroneCountChanged(int activeCount, int maximumCount)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (healthController == null || statusText == null)
                return;

            int shells = ammoStorage?.GetAmount(AmmoType.CannonShell) ?? 0;
            int shellCapacity = ammoStorage?.GetCapacity(AmmoType.CannonShell) ?? 0;
            float threat = threatDirector?.TotalThreat ?? 0f;
            float vibration = threatDirector?.CurrentNoise ?? 0f;
            int activeDrones = droneBay?.ActiveDroneCount ?? 0;
            int maximumDrones = droneBay?.MaximumActiveDrones ?? 0;
            int miningDroneCost =
                droneBay?.GetMetalCost(DroneType.Mining) ?? 0;
            int explosiveDroneCost =
                droneBay?.GetMetalCost(DroneType.Explosive) ?? 0;

            statusText.text =
                "<color=#68E0CE><b>MOBILE BASE</b></color>\n" +
                $"INTEGRITY   {healthController.CurrentHealth,3} / " +
                $"{healthController.MaxHealth}\n" +
                $"SHELLS      {shells,3} / {shellCapacity}\n" +
                $"DRONES      {activeDrones,3} / {maximumDrones}\n" +
                $"THREAT      {threat,5:0.0}\n" +
                $"VIBRATION   {vibration,5:0.0}\n" +
                $"<color=#86E6D5>[1] MINER {miningDroneCost}M</color>   " +
                $"<color=#FF9A3D>[2] BOMBER {explosiveDroneCost}M</color>";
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
