using System;
using System.Collections.Generic;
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

        public event Action<AmmoType, int, int> Changed;

        private void Awake()
        {
            amounts.Clear();

            foreach (AmmoSlot slot in slots)
                amounts[slot.Type] = slot.InitialAmount;
        }

        public int GetAmount(AmmoType type)
        {
            return amounts.GetValueOrDefault(type);
        }

        public int GetCapacity(AmmoType type)
        {
            foreach (AmmoSlot slot in slots)
            {
                if (slot.Type == type)
                    return slot.Capacity;
            }

            return 0;
        }

        public int GetFreeSpace(AmmoType type)
        {
            return Mathf.Max(0, GetCapacity(type) - GetAmount(type));
        }

        public int AddUpTo(AmmoType type, int requestedAmount)
        {
            int acceptedAmount = Mathf.Min(requestedAmount, GetFreeSpace(type));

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
