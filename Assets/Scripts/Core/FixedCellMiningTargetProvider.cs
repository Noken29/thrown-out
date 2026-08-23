using Arena;
using Arena.Cell;
using UnityEngine;

namespace Core
{
    [DisallowMultipleComponent]
    public sealed class FixedCellMiningTargetProvider : MiningTargetProvider
    {
        [SerializeField]
        private ArenaController arenaController;

        [SerializeField]
        private Transform miningPoint;

        private void Awake()
        {
            if (arenaController != null)
                return;

            Debug.LogError(
                $"{nameof(FixedCellMiningTargetProvider)} needs an arena reference.",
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

            return arenaController.TryGetResourceAtWorld(worldPosition, out target);
        }
    }
}
