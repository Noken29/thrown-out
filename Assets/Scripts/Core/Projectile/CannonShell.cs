using Balance;
using Core.Health;
using UnityEngine;

namespace Core.Projectile
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CannonShell : MonoBehaviour, IProjectile
    {
        private Rigidbody2D rb;
        
        public Team ProducerTeam { get; set; }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
        }

        public void Launch(Team team, Vector2 direction)
        {
            ProducerTeam = team;
            if (direction.sqrMagnitude < 0.0001f)
            {
                Destroy(gameObject);
                return;
            }

            direction.Normalize();

            // The shell sprite points up, so its local Y axis faces the target.
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            CombatBalance combat = GameBalanceConfig.Current.Combat;
            rb.linearVelocity = direction * combat.cannonShellSpeed;

            Destroy(gameObject, combat.cannonShellLifetime);
        }
        
        private void OnTriggerEnter2D(Collider2D other)
        {
            HealthController otherHealthController =
                other.GetComponentInParent<HealthController>();
            
            if (otherHealthController == null)
                return;
            
            if (ProducerTeam == otherHealthController.Team)
                return;

            otherHealthController.ApplyDamage(
                GameBalanceConfig.Current.Combat.cannonShellDamage);
            Destroy(gameObject);
        }
    }
}
