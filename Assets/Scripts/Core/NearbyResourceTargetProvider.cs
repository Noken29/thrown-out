using Arena;
using Arena.Cell;
using UnityEngine;

namespace Core
{
    public sealed class NearbyResourceTargetProvider : MiningTargetProvider
    {
        [SerializeField]
        private ArenaController arenaController;

        [SerializeField]
        private Transform miningPoint;

        [SerializeField, Min(0)]
        private int searchRadius = 3;

        public override bool TryGetTarget(out ResourceCell target)
        {
            Vector3 worldPosition = miningPoint != null
                ? miningPoint.position
                : transform.position;

            return arenaController.TryFindClosestResource(
                worldPosition,
                searchRadius,
                out target);
        }
    }
}
