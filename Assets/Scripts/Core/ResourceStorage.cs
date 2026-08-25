using System;
using System.Collections.Generic;
using Arena.Cell;
using Balance;
using UnityEngine;

namespace Core
{
    [DisallowMultipleComponent]
    public sealed class ResourceStorage : MonoBehaviour, IResourceStorage
    {
        [Serializable]
        private struct ResourceSlot
        {
            [SerializeField]
            private ResourceType type;

            [SerializeField, Min(0)]
            private int capacity;

            [SerializeField, Min(0)]
            private int initialAmount;

            public ResourceType Type => type;
            public int Capacity => Mathf.Max(0, capacity);
            public int InitialAmount => Mathf.Clamp(initialAmount, 0, Capacity);

            public ResourceSlot(
                ResourceType type,
                int capacity,
                int initialAmount = 0)
            {
                this.type = type;
                this.capacity = capacity;
                this.initialAmount = initialAmount;
            }
        }

        [SerializeField]
        private List<ResourceSlot> slots = new()
        {
            new ResourceSlot(ResourceType.Metal, 200),
            new ResourceSlot(ResourceType.Echolith, 100)
        };

        private readonly Dictionary<ResourceType, int> capacities = new();
        private readonly Dictionary<ResourceType, int> amounts = new();
        private bool initialized;

        public event Action<ResourceType, int, int> Changed;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (initialized)
                return;

            capacities.Clear();
            amounts.Clear();

            foreach (ResourceSlot slot in slots)
            {
                if (capacities.ContainsKey(slot.Type))
                {
                    Debug.LogWarning(
                        $"Duplicate {slot.Type} slot in {nameof(ResourceStorage)}; " +
                        "the last slot wins.",
                        this);
                }

                EconomyBalance economy = GameBalanceConfig.Current.Economy;
                int capacity = slot.Type switch
                {
                    ResourceType.Metal => Mathf.Max(
                        0,
                        economy.metalStorageCapacity),
                    ResourceType.Echolith => Mathf.Max(
                        0,
                        economy.echolithStorageCapacity),
                    _ => slot.Capacity
                };
                int initialAmount = slot.Type switch
                {
                    ResourceType.Metal => Mathf.Clamp(
                        economy.initialMetal,
                        0,
                        capacity),
                    ResourceType.Echolith => Mathf.Clamp(
                        economy.initialEcholith,
                        0,
                        capacity),
                    _ => slot.InitialAmount
                };

                capacities[slot.Type] = capacity;
                amounts[slot.Type] = initialAmount;
            }

            initialized = true;
        }

        public int GetAmount(ResourceType type)
        {
            EnsureInitialized();
            return amounts.GetValueOrDefault(type);
        }

        public int GetCapacity(ResourceType type)
        {
            EnsureInitialized();
            return capacities.GetValueOrDefault(type);
        }

        public int GetFreeSpace(ResourceType type)
        {
            return Mathf.Max(0, GetCapacity(type) - GetAmount(type));
        }

        public int AddUpTo(ResourceType type, int requestedAmount)
        {
            int acceptedAmount = Mathf.Min(
                Mathf.Max(0, requestedAmount),
                GetFreeSpace(type));

            if (acceptedAmount <= 0)
                return 0;

            int newAmount = GetAmount(type) + acceptedAmount;
            amounts[type] = newAmount;
            Changed?.Invoke(type, newAmount, GetCapacity(type));
            return acceptedAmount;
        }

        public bool ContainsAtLeast(ResourceType type, int requestedAmount)
        {
            return requestedAmount >= 0 && GetAmount(type) >= requestedAmount;
        }

        public bool TryRemove(ResourceType type, int requestedAmount)
        {
            if (requestedAmount <= 0 || !ContainsAtLeast(type, requestedAmount))
                return false;

            int newAmount = GetAmount(type) - requestedAmount;
            amounts[type] = newAmount;
            Changed?.Invoke(type, newAmount, GetCapacity(type));
            return true;
        }

        public bool TryRemove(
            IReadOnlyDictionary<ResourceType, int> requestedAmounts)
        {
            if (requestedAmounts == null || requestedAmounts.Count == 0)
                return false;

            foreach (KeyValuePair<ResourceType, int> request in requestedAmounts)
            {
                if (request.Value <= 0 ||
                    !ContainsAtLeast(request.Key, request.Value))
                {
                    return false;
                }
            }

            foreach (KeyValuePair<ResourceType, int> request in requestedAmounts)
            {
                int newAmount = GetAmount(request.Key) - request.Value;
                amounts[request.Key] = newAmount;
                Changed?.Invoke(
                    request.Key,
                    newAmount,
                    GetCapacity(request.Key));
            }

            return true;
        }

        public bool Remove(ResourceType type, int requestedAmount)
        {
            return TryRemove(type, requestedAmount);
        }
    }
}
