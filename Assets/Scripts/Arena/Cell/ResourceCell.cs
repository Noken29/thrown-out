using UnityEngine;

namespace Arena.Cell
{
    public sealed class ResourceCell : ICell
    {
        public Vector3Int Position { get; }
        public ResourceType Type { get; }
        public int VeinId { get; }
        public int InitialAmount { get; }
        public int Capacity { get; }
        public int RemainingAmount { get; private set; }
        public bool IsDepleted => RemainingAmount <= 0;
        public float RemainingRatio =>
            Capacity <= 0 ? 0f : (float)RemainingAmount / Capacity;

        public ResourceRichness Richness
        {
            get
            {
                if (RemainingRatio > 0.75f)
                    return ResourceRichness.Rich;

                if (RemainingRatio > 0.5f)
                    return ResourceRichness.Normal;

                if (RemainingRatio > 0.25f)
                    return ResourceRichness.Poor;

                return ResourceRichness.VeryPoor;
            }
        }

        public event System.Action<ResourceCell> AmountChanged;
        public event System.Action<ResourceCell> Depleted;

        public ResourceCell(Vector3Int position, ResourceType type, int initialAmount)
            : this(
                position,
                type,
                initialAmount,
                initialAmount,
                position.GetHashCode())
        {
        }

        public ResourceCell(
            Vector3Int position,
            ResourceType type,
            int initialAmount,
            int capacity)
            : this(
                position,
                type,
                initialAmount,
                capacity,
                position.GetHashCode())
        {
        }

        public ResourceCell(
            Vector3Int position,
            ResourceType type,
            int initialAmount,
            int capacity,
            int veinId)
        {
            Position = position;
            Type = type;
            VeinId = veinId;
            Capacity = Mathf.Max(1, capacity);
            InitialAmount = Mathf.Clamp(initialAmount, 0, Capacity);
            RemainingAmount = InitialAmount;
        }

        public int ExtractUpTo(int requestedAmount)
        {
            if (requestedAmount <= 0 || IsDepleted)
                return 0;

            int extractedAmount = Mathf.Min(RemainingAmount, requestedAmount);
            RemainingAmount -= extractedAmount;
            AmountChanged?.Invoke(this);

            if (IsDepleted)
                Depleted?.Invoke(this);

            return extractedAmount;
        }
    }
}
