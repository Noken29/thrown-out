using System.Collections.Generic;
using Arena.Cell;
using Balance;
using Core;
using Core.Health;
using UnityEngine;

namespace MobileBase
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HealthController), typeof(ResourceStorage))]
    public sealed class BaseRepairController : MonoBehaviour
    {
        [SerializeField]
        private HealthController healthController;

        [SerializeField]
        private ResourceStorage resourceStorage;

        private void Awake()
        {
            if (healthController == null)
                healthController = GetComponent<HealthController>();

            if (resourceStorage == null)
                resourceStorage = GetComponent<ResourceStorage>();
        }

        public bool TryRepair()
        {
            if (healthController == null ||
                resourceStorage == null ||
                healthController.IsDead ||
                healthController.CurrentHealth >= healthController.MaxHealth)
            {
                return false;
            }

            EconomyBalance economy = GameBalanceConfig.Current.Economy;
            var costs = new Dictionary<ResourceType, int>
            {
                [ResourceType.Metal] = economy.baseRepairMetalCost,
                [ResourceType.Echolith] = economy.baseRepairEcholithCost
            };

            if (!resourceStorage.TryRemove(costs))
                return false;

            int healed = healthController.ApplyHeal(economy.baseRepairHealthAmount);

            if (healed > 0)
                return true;

            // Keep the transaction safe if health changed in the same frame.
            resourceStorage.AddUpTo(
                ResourceType.Metal,
                economy.baseRepairMetalCost);
            resourceStorage.AddUpTo(
                ResourceType.Echolith,
                economy.baseRepairEcholithCost);
            return false;
        }
    }
}
