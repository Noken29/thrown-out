using Core.Health;
using UnityEngine;

namespace Enemies
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyController : MonoBehaviour
    {
        private const float MovementSqrThreshold = 0.0001f;

        [SerializeField, Min(0f)]
        private float speed = 2f;
        
        [SerializeField] 
        private HealthController healthController;

        [Header("Visual")]
        [SerializeField]
        private Transform visualRoot;

        [SerializeField]
        private Animator animator;

        [SerializeField, Min(0f)]
        private float movementAnimationSpeed = 1f;

        private Rigidbody2D rb;
        private Transform target;
        private EnemyExplosionTelegraph explosionTelegraph;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            if (visualRoot == null)
            {
                SpriteRenderer spriteRenderer = GetComponentInChildren<SpriteRenderer>();
                visualRoot = spriteRenderer != null ? spriteRenderer.transform : transform;
            }

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            explosionTelegraph = GetComponent<EnemyExplosionTelegraph>();

            UpdateVisual(Vector2.zero);
            
            healthController.Dead += OnDead;
        }

        public void Initialize(Transform newTarget)
        {
            target = newTarget;
            explosionTelegraph?.SetTarget(newTarget);
        }

        private void FixedUpdate()
        {
            Vector2 velocity = Vector2.zero;

            if (target == null)
            {
                ApplyVelocity(velocity);
                return;
            }

            Vector2 offset = (Vector2)target.position - rb.position;

            if (offset.sqrMagnitude > MovementSqrThreshold)
                velocity = offset.normalized * speed;

            ApplyVelocity(velocity);
        }

        private void ApplyVelocity(Vector2 velocity)
        {
            rb.linearVelocity = velocity;
            UpdateVisual(velocity);
        }

        private void UpdateVisual(Vector2 velocity)
        {
            bool isMoving = velocity.sqrMagnitude > MovementSqrThreshold;

            if (animator != null)
                animator.speed = isMoving ? movementAnimationSpeed : 0f;

            if (isMoving && visualRoot != null)
                visualRoot.up = velocity.normalized;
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
