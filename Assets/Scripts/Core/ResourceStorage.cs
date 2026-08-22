using System.Collections.Generic;
using Arena.Cell;
using UnityEngine;

namespace Core
{
    public sealed class ResourceStorage : MonoBehaviour, IResourceStorage
    {
        public event System.Action<ResourceType, int, int> Changed;

        private readonly Dictionary<ResourceType, int> _resources = new();

        [SerializeField, Min(0)]
        private int metalCapacity = 200;

        [SerializeField, Min(0)]
        private int echolithCapacity = 100;

        public int GetAmount(ResourceType type)
        {
            return _resources.GetValueOrDefault(type);
        }

        public int GetCapacity(ResourceType type)
        {
            if (type == ResourceType.Metal)
                return metalCapacity;

            if (type == ResourceType.Echolith)
                return echolithCapacity;

            return 0;
        }

        public int GetFreeSpace(ResourceType type)
        {
            return Mathf.Max(0, GetCapacity(type) - GetAmount(type));
        }

        public int AddUpTo(ResourceType type, int requestedAmount)
        {
            int acceptedAmount = Mathf.Min(requestedAmount, GetFreeSpace(type));

            if (acceptedAmount <= 0)
                return 0;

            int newAmount = GetAmount(type) + acceptedAmount;
            _resources[type] = newAmount;
            Changed?.Invoke(type, newAmount, GetCapacity(type));
            return acceptedAmount;
        }

        public bool Remove(ResourceType type, int requestedAmount)
        {
            if (requestedAmount <= 0 || GetAmount(type) - requestedAmount < 0)
                return false;
            
            int newAmount = GetAmount(type) - requestedAmount;
            _resources[type] = newAmount;
            Changed?.Invoke(type, newAmount, GetCapacity(type));
            return true;
        }
    }
}
