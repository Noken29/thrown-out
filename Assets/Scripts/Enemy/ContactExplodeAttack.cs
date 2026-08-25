using Balance;
using Core.Health;
using UnityEngine;

namespace Enemies
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HealthController))]
    public sealed class ContactExplodeAttack : EnemyAttackBehaviour
    {
        [SerializeField]
        private HealthController healthController;

        private void Awake()
        {
            if (healthController == null)
                healthController = GetComponent<HealthController>();
        }

        public override bool CanAttack(
            Vector2 attackerPosition,
            HealthController attackerHealth,
            Transform target)
        {
            return false;
        }

        public override void TickAttack(
            HealthController attackerHealth,
            Transform target,
            float deltaTime)
        {
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (healthController == null || healthController.IsDead)
                return;

            HealthController targetHealth =
                other.GetComponentInParent<HealthController>();

            if (!CanDamage(healthController, targetHealth))
                return;

            targetHealth.ApplyDamage(
                GameBalanceConfig.Current.Combat.explosiveContactDamage);
            healthController.Kill();
        }
    }
}
