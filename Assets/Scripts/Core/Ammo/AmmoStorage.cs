using System;
using System.Collections.Generic;
using Balance;
using UnityEngine;

namespace Core.Ammo
{
    public sealed class AmmoStorage : MonoBehaviour
    {
        [Serializable]
        private struct AmmoSlot
        {
            [SerializeField]
            private AmmoType type;

            [SerializeField, Min(0)]
            private int capacity;

            [SerializeField, Min(0)]
            private int initialAmount;

            public AmmoType Type => type;
            public int Capacity => Mathf.Max(0, capacity);
            public int InitialAmount => Mathf.Clamp(initialAmount, 0, Capacity);

            public AmmoSlot(AmmoType type, int capacity, int initialAmount)
            {
                this.type = type;
                this.capacity = capacity;
                this.initialAmount = initialAmount;
            }
        }

        [SerializeField]
        private List<AmmoSlot> slots = new()
        {
            new AmmoSlot(AmmoType.CannonShell, 20, 20)
        };

        private readonly Dictionary<AmmoType, int> amounts = new();
        private readonly Dictionary<AmmoType, int> capacities = new();
        private bool initialized;

        public event Action<AmmoType, int, int> Changed;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (initialized)
                return;

            amounts.Clear();
            capacities.Clear();

            foreach (AmmoSlot slot in slots)
            {
                if (capacities.ContainsKey(slot.Type))
                {
                    Debug.LogWarning(
                        $"Duplicate {slot.Type} slot in {nameof(AmmoStorage)}; " +
                        "the last slot wins.",
                        this);
                }

                int capacity = slot.Type == AmmoType.CannonShell
                    ? Mathf.Max(
                        0,
                        GameBalanceConfig.Current.Economy.shellCapacity)
                    : slot.Capacity;
                int initialAmount = slot.Type == AmmoType.CannonShell
                    ? Mathf.Clamp(
                        GameBalanceConfig.Current.Economy.initialShells,
                        0,
                        capacity)
                    : slot.InitialAmount;

                capacities[slot.Type] = capacity;
                amounts[slot.Type] = initialAmount;
            }

            initialized = true;
        }

        public int GetAmount(AmmoType type)
        {
            EnsureInitialized();
            return amounts.GetValueOrDefault(type);
        }

        public int GetCapacity(AmmoType type)
        {
            EnsureInitialized();
            return capacities.GetValueOrDefault(type);
        }

        public int GetFreeSpace(AmmoType type)
        {
            return Mathf.Max(0, GetCapacity(type) - GetAmount(type));
        }

        public int AddUpTo(AmmoType type, int requestedAmount)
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

        public bool TryConsume(AmmoType type, int requestedAmount)
        {
            if (requestedAmount <= 0 || GetAmount(type) < requestedAmount)
                return false;

            int newAmount = GetAmount(type) - requestedAmount;
            amounts[type] = newAmount;
            Changed?.Invoke(type, newAmount, GetCapacity(type));
            return true;
        }
    }
}
