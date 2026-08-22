using Core.Health;
using UnityEngine;

namespace Enemies
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyController : MonoBehaviour
    {
        [SerializeField, Min(0f)]
        private float speed = 2f;
        
        [SerializeField] 
        private HealthController healthController;

        private Rigidbody2D rb;
        private Transform target;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            
            healthController.Dead += OnDead;
        }

        public void Initialize(Transform newTarget)
        {
            target = newTarget;
        }

        private void FixedUpdate()
        {
            if (target == null)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 direction =
                ((Vector2)target.position - rb.position).normalized;

            rb.linearVelocity = direction * speed;
        }

        public void OnDead()
        {
            healthController.Dead -= OnDead;
            Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var otherHealthController = other.GetComponentInParent<HealthController>();
            
            if (otherHealthController == null)
                return;
            
            if (healthController.team == otherHealthController.team)
                return;
            
            otherHealthController.ApplyDamage(1);
            healthController.ApplyDamage(healthController.initialHealthAmount);
        }
    }
}