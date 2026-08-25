using UnityEngine;

namespace Drones
{
    [DisallowMultipleComponent]
    public sealed class DroneAnimationView : MonoBehaviour
    {
        [SerializeField]
        private Transform visualRoot;

        [SerializeField]
        private Animator animator;

        [SerializeField]
        private string flyingState;

        [SerializeField]
        private string workingState;

        private int flyingStateHash;
        private int workingStateHash;
        private DroneVisualState currentState = DroneVisualState.Uninitialized;

        private void Awake()
        {
            if (visualRoot == null)
                visualRoot = transform;

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            flyingStateHash = GetStateHash(flyingState);
            workingStateHash = GetStateHash(workingState);
        }

        public void Face(Vector2 direction)
        {
            if (visualRoot != null && direction.sqrMagnitude > 0.0001f)
                visualRoot.up = direction.normalized;
        }

        public void SetFlying() => EnterState(DroneVisualState.Flying);

        public void SetWorking() => EnterState(DroneVisualState.Working);

        public void SetVisible(bool visible)
        {
            if (visualRoot == null)
                return;

            if (visualRoot != transform)
            {
                visualRoot.gameObject.SetActive(visible);
                return;
            }

            foreach (Renderer visualRenderer in
                     visualRoot.GetComponentsInChildren<Renderer>(true))
            {
                visualRenderer.enabled = visible;
            }
        }

        public void SetDead()
        {
            currentState = DroneVisualState.Dead;

            if (animator != null)
                animator.speed = 0f;
        }

        private void EnterState(DroneVisualState state)
        {
            if (currentState == state)
                return;

            currentState = state;

            if (animator == null)
                return;

            int stateHash = state == DroneVisualState.Working
                ? workingStateHash
                : flyingStateHash;

            if (stateHash != 0)
                animator.Play(stateHash, 0, 0f);

            animator.speed = 1f;
        }

        private static int GetStateHash(string stateName)
        {
            return string.IsNullOrWhiteSpace(stateName)
                ? 0
                : Animator.StringToHash(stateName);
        }

        private enum DroneVisualState
        {
            Uninitialized,
            Flying,
            Working,
            Dead
        }
    }
}
