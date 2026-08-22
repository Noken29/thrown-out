using UnityEngine;

namespace Arena.Cell
{
    public sealed class ResourceCell : ICell
    {
        public Vector3Int Position { get; }
        public ResourceType Type { get; }
        public int InitialAmount { get; }
        public int RemainingAmount { get; private set; }
        public bool IsDepleted => RemainingAmount <= 0;

        public event System.Action<ResourceCell> Depleted;

        public ResourceCell(Vector3Int position, ResourceType type, int initialAmount)
        {
            Position = position;
            Type = type;
            InitialAmount = Mathf.Max(0, initialAmount);
            RemainingAmount = InitialAmount;
        }

        public int ExtractUpTo(int requestedAmount)
        {
            if (requestedAmount <= 0 || IsDepleted)
                return 0;

            int extractedAmount = Mathf.Min(RemainingAmount, requestedAmount);
            RemainingAmount -= extractedAmount;

            if (IsDepleted)
                Depleted?.Invoke(this);

            return extractedAmount;
        }
    }
}
