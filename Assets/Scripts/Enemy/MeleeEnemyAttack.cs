using Core.Health;
using UnityEngine;

namespace Enemies
{
    [DisallowMultipleComponent]
    public sealed class MeleeEnemyAttack : EnemyAttackBehaviour
    {
        [SerializeField, Min(1)]
        private int damage = 1;

        [SerializeField, Min(0.1f)]
        private float range = 0.9f;

        [SerializeField, Min(0.05f)]
        private float interval = 0.6f;

        private float timeUntilHit;
        private bool attackInProgress;

        public override bool CanAttack(
            Vector2 attackerPosition,
            HealthController attackerHealth,
            Transform target)
        {
            HealthController targetHealth = ResolveHealth(target);

            if (!CanDamage(attackerHealth, targetHealth))
                return false;

            Vector2 offset = (Vector2)target.position - attackerPosition;
            return offset.sqrMagnitude <= range * range;
        }

        public override void TickAttack(
            HealthController attackerHealth,
            Transform target,
            float deltaTime)
        {
            if (!attackInProgress)
            {
                attackInProgress = true;
                timeUntilHit = interval;
            }

            timeUntilHit -= deltaTime;

            if (timeUntilHit > 0f)
                return;

            HealthController targetHealth = ResolveHealth(target);

            if (CanDamage(attackerHealth, targetHealth))
                targetHealth.ApplyDamage(damage);

            timeUntilHit += interval;
        }

        public override void CancelAttack()
        {
            attackInProgress = false;
            timeUntilHit = 0f;
        }

        private void OnValidate()
        {
            damage = Mathf.Max(1, damage);
            range = Mathf.Max(0.1f, range);
            interval = Mathf.Max(0.05f, interval);
        }
    }
}
