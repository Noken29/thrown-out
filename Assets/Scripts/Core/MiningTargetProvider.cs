using Arena.Cell;
using UnityEngine;

namespace Core
{
    public abstract class MiningTargetProvider : MonoBehaviour
    {
        public abstract bool TryGetTarget(out ResourceCell target);
    }
}
