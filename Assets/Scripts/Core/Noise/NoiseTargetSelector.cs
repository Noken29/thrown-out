using UnityEngine;

namespace Core.Noise
{
    [DisallowMultipleComponent]
    public sealed class NoiseTargetSelector : MonoBehaviour
    {
        [SerializeField, Min(0.05f)]
        private float retargetInterval = 0.35f;

        [SerializeField, Range(0f, 2f)]
        private float switchAdvantage = 0.2f;

        [SerializeField, Min(0.1f)]
        private float distanceFloor = 1f;

        private NoiseSource currentSource;
        private Transform fallbackTarget;
        private Transform currentTarget;
        private float timeUntilRetarget;

        public Transform CurrentTarget => currentTarget;

        public void SetFallbackTarget(Transform target)
        {
            fallbackTarget = target;
            timeUntilRetarget = 0f;
        }

        public Transform Tick(float deltaTime)
        {
            timeUntilRetarget -= deltaTime;

            if (timeUntilRetarget <= 0f || currentTarget == null)
                Retarget();

            return currentTarget;
        }

        private void Retarget()
        {
            timeUntilRetarget = retargetInterval;
            currentSource = NoiseSource.FindBestFor(
                transform.position,
                currentSource,
                switchAdvantage,
                distanceFloor);

            currentTarget = currentSource != null
                ? currentSource.TargetTransform
                : fallbackTarget;
        }
    }
}
