using Core.Health;
using Core.Noise;
using UnityEngine;

namespace Enemies
{
    [DisallowMultipleComponent]
    [RequireComponent(
        typeof(Rigidbody2D),
        typeof(HealthController),
        typeof(NoiseTargetSelector))]
    public sealed class EnemyController : MonoBehaviour
    {
        private const float MovementSqrThreshold = 0.0001f;

        [Header("Movement")]
        [SerializeField, Min(0f)]
        private float speed = 2f;

        [Header("Dependencies")]
        [SerializeField]
        private HealthController healthController;

        [SerializeField]
        private EnemyAttackBehaviour attackBehaviour;

        [SerializeField]
        private EnemyAnimationView animationView;

        [Header("Death")]
        [SerializeField, Min(0f)]
        private float deathVisualDuration = 0.18f;

        private Rigidbody2D rb;
        private NoiseTargetSelector targetSelector;
        private Transform currentTarget;
        private bool isDead;

        public Transform CurrentTarget => currentTarget;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            targetSelector = GetComponent<NoiseTargetSelector>();

            if (healthController == null)
                healthController = GetComponent<HealthController>();

            if (attackBehaviour == null)
                attackBehaviour = GetComponent<EnemyAttackBehaviour>();

            if (animationView == null)
                animationView = GetComponent<EnemyAnimationView>();

            healthController.Dead += OnDead;
            ApplyMotion(Vector2.zero, Vector2.zero, false);
        }

        private void OnDestroy()
        {
            if (healthController != null)
                healthController.Dead -= OnDead;
        }

        public void Initialize(Transform fallbackTarget)
        {
            targetSelector.SetFallbackTarget(fallbackTarget);
        }

        private void FixedUpdate()
        {
            if (isDead)
                return;

            Transform selectedTarget = targetSelector.Tick(Time.fixedDeltaTime);

            if (selectedTarget != currentTarget)
            {
                attackBehaviour?.CancelAttack();
                currentTarget = selectedTarget;
            }

            if (currentTarget == null)
            {
                ApplyMotion(Vector2.zero, Vector2.zero, false);
                return;
            }

            Vector2 offset = (Vector2)currentTarget.position - rb.position;
            bool canAttack = attackBehaviour != null &&
                             attackBehaviour.CanAttack(
                                 rb.position,
                                 healthController,
                                 currentTarget);

            if (canAttack)
            {
                ApplyMotion(Vector2.zero, offset, true);
                attackBehaviour.TickAttack(
                    healthController,
                    currentTarget,
                    Time.fixedDeltaTime);
                return;
            }

            attackBehaviour?.CancelAttack();

            Vector2 velocity = offset.sqrMagnitude > MovementSqrThreshold
                ? offset.normalized * speed
                : Vector2.zero;

            ApplyMotion(velocity, offset, false);
        }

        private void OnDisable()
        {
            attackBehaviour?.CancelAttack();

            if (!isDead && rb != null)
                rb.linearVelocity = Vector2.zero;
        }

        private void ApplyMotion(
            Vector2 velocity,
            Vector2 facingDirection,
            bool isAttacking)
        {
            rb.linearVelocity = velocity;
            animationView?.SetMotion(
                velocity,
                facingDirection,
                isAttacking);
        }

        private void OnDead()
        {
            if (isDead)
                return;

            isDead = true;
            attackBehaviour?.CancelAttack();
            animationView?.SetDead();

            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;

            foreach (Collider2D enemyCollider in
                     GetComponentsInChildren<Collider2D>())
            {
                enemyCollider.enabled = false;
            }

            enabled = false;
            Destroy(gameObject, deathVisualDuration);
        }
    }
}
