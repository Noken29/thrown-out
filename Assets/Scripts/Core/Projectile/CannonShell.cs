using Core.Health;
using UnityEngine;

namespace Core.Projectile
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CannonShell : MonoBehaviour, IProjectile
    {
        [SerializeField, Min(0f)]
        private float speed = 12f;

        [SerializeField, Min(0.1f)]
        private float lifetime = 4f;
        
        [SerializeField, Min(1)]
        private int damage = 1;
        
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
            rb.linearVelocity = direction * speed;

            Destroy(gameObject, lifetime);
        }
        
        private void OnTriggerEnter2D(Collider2D other)
        {
            HealthController otherHealthController =
                other.GetComponentInParent<HealthController>();
            
            if (otherHealthController == null)
                return;
            
            if (ProducerTeam == otherHealthController.team)
                return;

            otherHealthController.ApplyDamage(damage);
            Destroy(gameObject);
        }
    }
}
