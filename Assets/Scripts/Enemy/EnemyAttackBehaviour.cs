using Core.Health;
using UnityEngine;

namespace Enemies
{
    public abstract class EnemyAttackBehaviour : MonoBehaviour
    {
        public abstract bool CanAttack(
            Vector2 attackerPosition,
            HealthController attackerHealth,
            Transform target);

        public abstract void TickAttack(
            HealthController attackerHealth,
            Transform target,
            float deltaTime);

        public virtual void CancelAttack()
        {
        }

        protected static HealthController ResolveHealth(Transform target)
        {
            return target != null
                ? target.GetComponentInParent<HealthController>()
                : null;
        }

        protected static bool CanDamage(
            HealthController attacker,
            HealthController target)
        {
            return attacker != null &&
                   target != null &&
                   !target.IsDead &&
                   attacker.Team != target.Team;
        }
    }
}
