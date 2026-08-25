using Balance;
using Core.Health;
using UnityEngine;

namespace Enemies
{
    [DisallowMultipleComponent]
    public sealed class MeleeEnemyAttack : EnemyAttackBehaviour
    {
        private float timeUntilHit;
        private bool attackInProgress;

        private CombatBalance Combat => GameBalanceConfig.Current.Combat;

        public override bool CanAttack(
            Vector2 attackerPosition,
            HealthController attackerHealth,
            Transform target)
        {
            HealthController targetHealth = ResolveHealth(target);

            if (!CanDamage(attackerHealth, targetHealth))
                return false;

            Vector2 offset = (Vector2)target.position - attackerPosition;
            float configuredRange = Mathf.Max(0.1f, Combat.biterAttackRange);
            return offset.sqrMagnitude <= configuredRange * configuredRange;
        }

        public override void TickAttack(
            HealthController attackerHealth,
            Transform target,
            float deltaTime)
        {
            if (!attackInProgress)
            {
                attackInProgress = true;
                timeUntilHit = 0f;
            }

            timeUntilHit -= deltaTime;

            if (timeUntilHit > 0f)
                return;

            HealthController targetHealth = ResolveHealth(target);

            if (CanDamage(attackerHealth, targetHealth))
                targetHealth.ApplyDamage(
                    Mathf.Max(1, Combat.biterDamage));

            timeUntilHit = Mathf.Max(
                0.05f,
                Combat.biterAttackInterval);
        }

        public override void CancelAttack()
        {
            attackInProgress = false;
            timeUntilHit = 0f;
        }

    }
}
