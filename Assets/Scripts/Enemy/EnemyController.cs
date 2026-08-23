using Core.Health;
using Core.Noise;
using UnityEngine;

namespace Enemies
{
    public enum EnemyAttackMode
    {
        ExplodeOnContact,
        Melee
    }

    [RequireComponent(typeof(Rigidbody2D), typeof(NoiseTargetSelector))]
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

        [SerializeField]
        private string movementAnimationState;

        [Header("Combat")]
        [SerializeField]
        private EnemyAttackMode attackMode = EnemyAttackMode.ExplodeOnContact;

        [SerializeField, Min(1)]
        private int damage = 1;

        [SerializeField, Min(0.1f)]
        private float attackRange = 0.9f;

        [SerializeField, Min(0.05f)]
        private float attackInterval = 0.6f;

        [SerializeField]
        private string attackAnimationState;

        [SerializeField, Min(0f)]
        private float attackAnimationSpeed = 1f;

        [Header("Spawning")]
        [SerializeField, Min(1)]
        private int spawnCost = 1;

        [SerializeField, Min(0.01f)]
        private float spawnWeight = 1f;

        [Header("Death")]
        [SerializeField, Min(0f)]
        private float deathVisualDuration = 0.18f;

        private Rigidbody2D rb;
        private NoiseTargetSelector targetSelector;
        private Transform currentTarget;
        private EnemyExplosionTelegraph explosionTelegraph;
        private int movementStateHash;
        private int attackStateHash;
        private float timeUntilAttack;
        private bool isAttacking;
        private bool isDead;

        public int SpawnCost => Mathf.Max(1, spawnCost);
        public float SpawnWeight => Mathf.Max(0.01f, spawnWeight);

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            targetSelector = GetComponent<NoiseTargetSelector>();

            if (healthController == null)
                healthController = GetComponent<HealthController>();

            if (visualRoot == null)
            {
                SpriteRenderer spriteRenderer = GetComponentInChildren<SpriteRenderer>();
                visualRoot = spriteRenderer != null ? spriteRenderer.transform : transform;
            }

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            movementStateHash = string.IsNullOrWhiteSpace(movementAnimationState)
                ? 0
                : Animator.StringToHash(movementAnimationState);
            attackStateHash = string.IsNullOrWhiteSpace(attackAnimationState)
                ? 0
                : Animator.StringToHash(attackAnimationState);

            explosionTelegraph = GetComponent<EnemyExplosionTelegraph>();
            UpdateVisual(Vector2.zero);

            if (healthController != null)
                healthController.Dead += OnDead;
        }

        public void Initialize(Transform fallbackTarget)
        {
            targetSelector.SetFallbackTarget(fallbackTarget);
        }

        private void FixedUpdate()
        {
            if (isDead)
                return;

            Vector2 velocity = Vector2.zero;
            Transform target = targetSelector.Tick(Time.fixedDeltaTime);

            if (target != currentTarget)
            {
                SetAttacking(false);
                timeUntilAttack = 0f;
                currentTarget = target;
                explosionTelegraph?.SetTarget(currentTarget);
            }

            if (currentTarget == null)
            {
                SetAttacking(false);
                ApplyVelocity(velocity, Vector2.zero);
                return;
            }

            Vector2 offset = (Vector2)currentTarget.position - rb.position;

            if (attackMode == EnemyAttackMode.Melee &&
                offset.sqrMagnitude <= attackRange * attackRange)
            {
                ApplyVelocity(Vector2.zero, offset);
                TickMeleeAttack();
                return;
            }

            SetAttacking(false);

            if (offset.sqrMagnitude > MovementSqrThreshold)
                velocity = offset.normalized * speed;

            ApplyVelocity(velocity, offset);
        }

        private void ApplyVelocity(Vector2 velocity, Vector2 facingDirection)
        {
            rb.linearVelocity = velocity;
            UpdateVisual(velocity, facingDirection);
        }

        private void UpdateVisual(Vector2 velocity)
        {
            UpdateVisual(velocity, velocity);
        }

        private void UpdateVisual(Vector2 velocity, Vector2 facingDirection)
        {
            bool isMoving = velocity.sqrMagnitude > MovementSqrThreshold;

            if (animator != null)
                animator.speed = isAttacking
                    ? attackAnimationSpeed
                    : isMoving ? movementAnimationSpeed : 0f;

            if (facingDirection.sqrMagnitude > MovementSqrThreshold && visualRoot != null)
                visualRoot.up = facingDirection.normalized;
        }

        private void TickMeleeAttack()
        {
            if (!isAttacking)
            {
                SetAttacking(true);
                timeUntilAttack = attackInterval;
            }

            timeUntilAttack -= Time.fixedDeltaTime;

            if (timeUntilAttack > 0f)
                return;

            HealthController targetHealth = currentTarget != null
                ? currentTarget.GetComponentInParent<HealthController>()
                : null;

            if (targetHealth != null &&
                healthController != null &&
                targetHealth.team != healthController.team)
                targetHealth.ApplyDamage(damage);

            timeUntilAttack += attackInterval;
        }

        private void SetAttacking(bool value)
        {
            if (isAttacking == value)
                return;

            isAttacking = value;

            if (animator == null)
                return;

            int stateHash = value ? attackStateHash : movementStateHash;

            if (stateHash != 0)
                animator.Play(stateHash, 0, 0f);
        }

        private void OnDead()
        {
            if (isDead)
                return;

            isDead = true;

            if (healthController != null)
                healthController.Dead -= OnDead;

            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;

            foreach (Collider2D enemyCollider in GetComponentsInChildren<Collider2D>())
                enemyCollider.enabled = false;

            if (explosionTelegraph != null)
                explosionTelegraph.enabled = false;

            enabled = false;
            Destroy(gameObject, deathVisualDuration);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isDead || attackMode != EnemyAttackMode.ExplodeOnContact)
                return;

            HealthController otherHealthController = other.GetComponentInParent<HealthController>();

            if (otherHealthController == null || healthController == null)
                return;

            if (healthController.team == otherHealthController.team)
                return;

            otherHealthController.ApplyDamage(damage);
            healthController.ApplyDamage(healthController.initialHealthAmount);
        }
    }
}
