using System.Collections.Generic;
using Balance;
using Core.Health;
using Core.Noise;
using UnityEngine;

namespace Enemies
{
    public enum EnemyArchetype
    {
        Biter = 0,
        Explosive = 1
    }

    [DisallowMultipleComponent]
    [RequireComponent(
        typeof(Rigidbody2D),
        typeof(HealthController),
        typeof(NoiseTargetSelector))]
    public sealed class EnemyController : MonoBehaviour
    {
        private const float MovementSqrThreshold = 0.0001f;
        private static readonly List<EnemyController> ActiveEnemies = new();

        [Header("Movement")]
        [SerializeField]
        private EnemyArchetype archetype;

        [Tooltip("How close enemies may run before they push apart.")]
        [SerializeField, Min(0.01f)]
        private float separationRadius = 0.75f;

        [SerializeField, Min(0f)]
        private float separationStrength = 1.5f;

        [Tooltip("Small sideways bias makes enemies approach from both sides.")]
        [SerializeField, Min(0f)]
        private float approachSpreadStrength = 0.65f;

        [SerializeField, Min(0.01f)]
        private float approachSpreadFadeDistance = 3f;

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
        private float approachSide;

        public Transform CurrentTarget => currentTarget;

        private float MoveSpeed
        {
            get
            {
                CombatBalance combat = GameBalanceConfig.Current.Combat;
                return Mathf.Max(
                    0f,
                    archetype == EnemyArchetype.Biter
                        ? combat.biterMoveSpeed
                        : combat.explosiveMoveSpeed);
            }
        }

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
            approachSide = UnityEngine.Random.value < 0.5f
                ? UnityEngine.Random.Range(-1f, -0.35f)
                : UnityEngine.Random.Range(0.35f, 1f);
            ApplyMotion(Vector2.zero, Vector2.zero, false);
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetActiveEnemies()
        {
            ActiveEnemies.Clear();
        }

        private void OnEnable()
        {
            if (!ActiveEnemies.Contains(this))
                ActiveEnemies.Add(this);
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

            Vector2 velocity = CalculateMovement(offset);

            ApplyMotion(velocity, offset, false);
        }

        private void OnDisable()
        {
            ActiveEnemies.Remove(this);
            attackBehaviour?.CancelAttack();

            if (!isDead && rb != null)
                rb.linearVelocity = Vector2.zero;
        }

        private Vector2 CalculateMovement(Vector2 targetOffset)
        {
            if (targetOffset.sqrMagnitude <= MovementSqrThreshold)
                return Vector2.zero;

            Vector2 direction = targetOffset.normalized;
            Vector2 tangent = new(-direction.y, direction.x);
            float spreadFade = Mathf.Clamp01(
                targetOffset.magnitude / approachSpreadFadeDistance);
            Vector2 desiredVelocity = direction * MoveSpeed +
                                      tangent * approachSide *
                                      approachSpreadStrength * spreadFade;
            Vector2 separation = CalculateSeparation();

            return Vector2.ClampMagnitude(
                desiredVelocity + separation * separationStrength,
                MoveSpeed);
        }

        private Vector2 CalculateSeparation()
        {
            Vector2 separation = Vector2.zero;
            float radiusSqr = separationRadius * separationRadius;

            for (int index = ActiveEnemies.Count - 1; index >= 0; index--)
            {
                EnemyController other = ActiveEnemies[index];

                if (other == null)
                {
                    ActiveEnemies.RemoveAt(index);
                    continue;
                }

                if (other == this || other.isDead)
                    continue;

                Vector2 away = rb.position - (Vector2)other.transform.position;
                float distanceSqr = away.sqrMagnitude;

                if (distanceSqr <= MovementSqrThreshold ||
                    distanceSqr >= radiusSqr)
                {
                    continue;
                }

                float distance = Mathf.Sqrt(distanceSqr);
                float weight = 1f - distance / separationRadius;
                separation += away / distance * weight;
            }

            return separation;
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
