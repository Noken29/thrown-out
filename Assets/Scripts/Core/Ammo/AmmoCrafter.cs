using System;
using System.Collections.Generic;
using Arena.Cell;
using Balance;
using UnityEngine;

namespace Core.Ammo
{
    [DisallowMultipleComponent]
    public sealed class AmmoCrafter : MonoBehaviour
    {
        [SerializeField]
        private ResourceStorage inputStorage;

        [SerializeField]
        private AmmoStorage outputStorage;

        [Header("Recipe")]
        [SerializeField]
        private AmmoType ammoType = AmmoType.CannonShell;

        [SerializeField]
        private List<ResourceCost> costs = new()
        {
            new ResourceCost(ResourceType.Metal, 1)
        };

        [SerializeField, Min(1)]
        private int outputAmount = 1;

        [SerializeField, Min(0.05f)]
        private float craftDuration = 0.5f;

        [SerializeField, Min(0)]
        private int targetStock = 20;

        private readonly Dictionary<ResourceType, int> recipeCosts = new();
        private bool craftInProgress;
        private float craftProgress;

        public bool IsCrafting => craftInProgress;
        public float CraftProgress01 => craftInProgress
            ? Mathf.Clamp01(craftProgress / CraftDuration)
            : 0f;

        private int OutputAmount => ammoType == AmmoType.CannonShell
            ? Mathf.Max(1, GameBalanceConfig.Current.Economy.shellsPerCraft)
            : Mathf.Max(1, outputAmount);

        private float CraftDuration => ammoType == AmmoType.CannonShell
            ? Mathf.Max(
                0.05f,
                GameBalanceConfig.Current.Economy.shellCraftDuration)
            : Mathf.Max(0.05f, craftDuration);

        private int TargetStock => ammoType == AmmoType.CannonShell
            ? Mathf.Max(0, GameBalanceConfig.Current.Economy.shellTargetStock)
            : Mathf.Max(0, targetStock);

        private void Awake()
        {
            if (inputStorage == null)
                inputStorage = GetComponent<ResourceStorage>();

            if (outputStorage == null)
                outputStorage = GetComponent<AmmoStorage>();

            BuildRecipeCostCache();
        }

        private void Update()
        {
            if (!craftInProgress)
            {
                TryBeginCraft();
                return;
            }

            craftProgress += Time.deltaTime;

            if (craftProgress >= CraftDuration)
                CompleteCraft();
        }

        private void OnDisable() => ResetProgress();

        private void TryBeginCraft()
        {
            if (!CanBeginCraft())
                return;

            craftProgress = 0f;
            craftInProgress = true;
        }

        private bool CanBeginCraft()
        {
            if (inputStorage == null || outputStorage == null)
                return false;

            int desiredStock = Mathf.Min(
                TargetStock,
                outputStorage.GetCapacity(ammoType));
            int currentStock = outputStorage.GetAmount(ammoType);

            if (currentStock + OutputAmount > desiredStock ||
                outputStorage.GetFreeSpace(ammoType) < OutputAmount)
            {
                return false;
            }

            foreach (KeyValuePair<ResourceType, int> cost in recipeCosts)
            {
                if (!inputStorage.ContainsAtLeast(cost.Key, cost.Value))
                    return false;
            }

            return true;
        }

        private void CompleteCraft()
        {
            if (!CanBeginCraft() || !inputStorage.TryRemove(recipeCosts))
            {
                ResetProgress();
                return;
            }

            int craftedAmount = outputStorage.AddUpTo(ammoType, OutputAmount);

            if (craftedAmount != OutputAmount)
            {
                throw new InvalidOperationException(
                    $"{nameof(AmmoStorage)} accepted {craftedAmount} of " +
                    $"{OutputAmount} {ammoType} after capacity validation.");
            }

            ResetProgress();
        }

        private void BuildRecipeCostCache()
        {
            recipeCosts.Clear();

            if (ammoType == AmmoType.CannonShell)
            {
                int metalCost = Mathf.Max(
                    0,
                    GameBalanceConfig.Current.Economy.shellMetalCost);

                if (metalCost > 0)
                    recipeCosts[ResourceType.Metal] = metalCost;

                return;
            }

            foreach (ResourceCost cost in costs)
            {
                if (cost.Amount <= 0)
                    continue;

                recipeCosts[cost.Type] =
                    recipeCosts.GetValueOrDefault(cost.Type) + cost.Amount;
            }
        }

        private void ResetProgress()
        {
            craftInProgress = false;
            craftProgress = 0f;
        }

        [Serializable]
        private struct ResourceCost
        {
            [SerializeField]
            private ResourceType type;

            [SerializeField, Min(0)]
            private int amount;

            public ResourceType Type => type;
            public int Amount => Mathf.Max(0, amount);

            public ResourceCost(ResourceType type, int amount)
            {
                this.type = type;
                this.amount = amount;
            }
        }
    }
}
