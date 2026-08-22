using System;
using Arena.Cell;
using UnityEngine;

namespace Core
{
    public static class ResourceTransfer
    {
        public static int Move(
            ResourceCell source,
            IResourceStorage destination,
            int requestedAmount)
        {
            if (source == null || destination == null || requestedAmount <= 0)
                return 0;

            int movableAmount = Mathf.Min(
                requestedAmount,
                source.RemainingAmount,
                destination.GetFreeSpace(source.Type));

            if (movableAmount <= 0)
                return 0;

            int extractedAmount = source.ExtractUpTo(movableAmount);
            int storedAmount = destination.AddUpTo(source.Type, extractedAmount);

            if (storedAmount != extractedAmount)
                throw new InvalidOperationException(
                    "Resource transfer invariant was broken: storage accepted less than was extracted.");

            return storedAmount;
        }
    }
}
