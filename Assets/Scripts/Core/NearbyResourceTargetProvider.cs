using Arena;
using Arena.Cell;
using UnityEngine;

namespace Core
{
    [DisallowMultipleComponent]
    public sealed class NearbyResourceTargetProvider : MiningTargetProvider
    {
        [SerializeField]
        private ArenaController arenaController;

        [SerializeField]
        private Transform miningPoint;

        [SerializeField, Min(0)]
        private int searchRadius = 3;

        private void Awake()
        {
            if (arenaController != null)
                return;

            Debug.LogError(
                $"{nameof(NearbyResourceTargetProvider)} needs an arena reference.",
                this);
            enabled = false;
        }

        public override bool TryGetTarget(out ResourceCell target)
        {
            if (arenaController == null)
            {
                target = null;
                return false;
            }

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
