using UnityEngine;

namespace Enemies
{
    [DisallowMultipleComponent]
    public sealed class EnemyAnimationView : MonoBehaviour
    {
        private const float MovementSqrThreshold = 0.0001f;

        [SerializeField]
        private Transform visualRoot;

        [SerializeField]
        private Animator animator;

        [SerializeField]
        private string movementState;

        [SerializeField]
        private string attackState;

        [SerializeField, Min(0f)]
        private float movementPlaybackSpeed = 1f;

        [SerializeField, Min(0f)]
        private float attackPlaybackSpeed = 1f;

        private int movementStateHash;
        private int attackStateHash;
        private VisualState currentState = VisualState.Uninitialized;

        private void Awake()
        {
            if (visualRoot == null)
            {
                SpriteRenderer spriteRenderer =
                    GetComponentInChildren<SpriteRenderer>();
                visualRoot = spriteRenderer != null
                    ? spriteRenderer.transform
                    : transform;
            }

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            movementStateHash = GetStateHash(movementState);
            attackStateHash = GetStateHash(attackState);
            SetMotion(Vector2.zero, Vector2.zero, false);
        }

        public void SetMotion(
            Vector2 velocity,
            Vector2 facingDirection,
            bool isAttacking)
        {
            if (facingDirection.sqrMagnitude > MovementSqrThreshold &&
                visualRoot != null)
            {
                visualRoot.up = facingDirection.normalized;
            }

            bool isMoving = velocity.sqrMagnitude > MovementSqrThreshold;
            VisualState nextState = isAttacking
                ? VisualState.Attacking
                : isMoving ? VisualState.Moving : VisualState.Idle;

            EnterState(nextState);

            if (animator == null)
                return;

            animator.speed = nextState switch
            {
                VisualState.Attacking => attackPlaybackSpeed,
                VisualState.Moving => movementPlaybackSpeed,
                _ => 0f
            };
        }

        public void SetDead()
        {
            currentState = VisualState.Dead;

            if (animator != null)
                animator.speed = 0f;
        }

        private void EnterState(VisualState nextState)
        {
            if (currentState == nextState)
                return;

            bool leavingAttack = currentState == VisualState.Attacking;
            currentState = nextState;

            if (animator == null)
                return;

            int stateHash = nextState == VisualState.Attacking
                ? attackStateHash
                : movementStateHash;

            if (stateHash != 0 &&
                (nextState != VisualState.Idle || leavingAttack))
            {
                animator.Play(stateHash, 0, 0f);
            }
        }

        private static int GetStateHash(string stateName)
        {
            return string.IsNullOrWhiteSpace(stateName)
                ? 0
                : Animator.StringToHash(stateName);
        }

        private enum VisualState
        {
            Uninitialized,
            Idle,
            Moving,
            Attacking,
            Dead
        }
    }
}
