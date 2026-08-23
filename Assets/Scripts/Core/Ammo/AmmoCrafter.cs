using Arena.Cell;
using UnityEngine;

namespace Core.Ammo
{
    public sealed class AmmoCrafter : MonoBehaviour
    {
        [SerializeField]
        private ResourceStorage inputStorage;

        [SerializeField]
        private AmmoStorage outputStorage;

        [SerializeField]
        private AmmoType ammoType = AmmoType.CannonShell;

        [SerializeField, Min(0)]
        private int metalCost = 3;

        [SerializeField, Min(0)]
        private int echolithCost;

        [SerializeField, Min(0.05f)]
        private float craftDuration = 0.5f;

        [SerializeField, Min(0)]
        private int targetStock = 20;

        private bool craftInProgress;
        private float craftProgress;

        public bool IsCrafting => craftInProgress;
        public float CraftProgress01 => craftInProgress
            ? Mathf.Clamp01(craftProgress / craftDuration)
            : 0f;

        private void Awake()
        {
            if (inputStorage == null)
                inputStorage = GetComponent<ResourceStorage>();

            if (outputStorage == null)
                outputStorage = GetComponent<AmmoStorage>();
        }

        private void Update()
        {
            if (!craftInProgress)
            {
                TryBeginCraft();
                return;
            }

            craftProgress += Time.deltaTime;

            if (craftProgress >= craftDuration)
                CompleteCraft();
        }

        private void OnDisable()
        {
            if (craftInProgress)
                RefundReservedResources();

            craftInProgress = false;
            craftProgress = 0f;
        }

        private void TryBeginCraft()
        {
            if (inputStorage == null || outputStorage == null)
                return;

            int desiredAmount = Mathf.Min(targetStock, outputStorage.GetCapacity(ammoType));

            if (outputStorage.GetAmount(ammoType) >= desiredAmount ||
                outputStorage.GetFreeSpace(ammoType) <= 0 ||
                inputStorage.GetAmount(ResourceType.Metal) < metalCost ||
                inputStorage.GetAmount(ResourceType.Echolith) < echolithCost)
            {
                return;
            }

            if (metalCost > 0)
                inputStorage.Remove(ResourceType.Metal, metalCost);

            if (echolithCost > 0)
                inputStorage.Remove(ResourceType.Echolith, echolithCost);

            craftProgress = 0f;
            craftInProgress = true;
        }

        private void CompleteCraft()
        {
            int craftedAmount = outputStorage.AddUpTo(ammoType, 1);

            if (craftedAmount == 0)
                RefundReservedResources();

            craftInProgress = false;
            craftProgress = 0f;
        }

        private void RefundReservedResources()
        {
            inputStorage?.AddUpTo(ResourceType.Metal, metalCost);
            inputStorage?.AddUpTo(ResourceType.Echolith, echolithCost);
        }
    }
}
