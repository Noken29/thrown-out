using Balance;
using Core.Health;
using UnityEngine;

namespace Drones
{
    [DisallowMultipleComponent]
    public sealed class ExplosiveDrone : DroneAgent
    {
        [SerializeField, Min(0.1f)]
        private float detectionRadius = 14f;

        [SerializeField, Min(0.05f)]
        private float impactDistance = 0.25f;

        [SerializeField, Min(0.05f)]
        private float retargetInterval = 0.2f;

        [Header("Waiting flight")]
        [SerializeField, Min(0.1f)]
        private float loiterRadius = 1.5f;

        [SerializeField]
        private float loiterDegreesPerSecond = 55f;

        [SerializeField, Min(0.1f)]
        private float homeProtectionRadius = 2.25f;

        private CombatTarget currentTarget;
        private float timeUntilRetarget;
        private float loiterAngle;
        private bool detonated;

        protected override void OnLaunched()
        {
            loiterAngle = Random.Range(0f, 360f);
            timeUntilRetarget = 0f;
        }

        private void FixedUpdate()
        {
            if (IsDead || Context.HomePoint == null)
                return;

            SetHomeProtection(
                Vector2.Distance(Position, Context.HomePoint.position) <=
                homeProtectionRadius);

            timeUntilRetarget -= Time.fixedDeltaTime;

            if (timeUntilRetarget <= 0f ||
                currentTarget == null ||
                !currentTarget.IsAvailable)
            {
                currentTarget = CombatTarget.FindHighestHealth(
                    Team.Enemy,
                    Position,
                    detectionRadius);
                timeUntilRetarget = retargetInterval;
            }

            if (currentTarget != null && currentTarget.IsAvailable)
            {
                if (FlyTowards(currentTarget.Position, impactDistance))
                    Detonate(currentTarget.Health);

                return;
            }

            loiterAngle += loiterDegreesPerSecond * Time.fixedDeltaTime;
            float radians = loiterAngle * Mathf.Deg2Rad;
            Vector2 offset = new(
                Mathf.Cos(radians),
                Mathf.Sin(radians));
            Vector2 loiterPoint =
                (Vector2)Context.HomePoint.position + offset * loiterRadius;
            FlyTowards(loiterPoint, 0.15f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (detonated || IsDead)
                return;

            HealthController targetHealth =
                other.GetComponentInParent<HealthController>();

            if (targetHealth == null || targetHealth.IsDead ||
                targetHealth.Team != Team.Enemy)
            {
                return;
            }

            Detonate(targetHealth);
        }

        private void Detonate(HealthController targetHealth)
        {
            if (detonated || targetHealth == null || targetHealth.IsDead)
                return;

            detonated = true;
            targetHealth.ApplyDamage(
                GameBalanceConfig.Current.Combat.explosiveDroneDamage);
            Health.Kill();
        }
    }
}
