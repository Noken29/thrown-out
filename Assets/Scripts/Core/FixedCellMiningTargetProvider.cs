using Arena;
using Arena.Cell;
using UnityEngine;

namespace Core
{
    public sealed class FixedCellMiningTargetProvider : MiningTargetProvider
    {
        [SerializeField]
        private ArenaController arenaController;

        [SerializeField]
        private Transform miningPoint;

        public override bool TryGetTarget(out ResourceCell target)
        {
            Vector3 worldPosition = miningPoint != null
                ? miningPoint.position
                : transform.position;

            return arenaController.TryGetResourceAtWorld(worldPosition, out target);
        }
    }
}
