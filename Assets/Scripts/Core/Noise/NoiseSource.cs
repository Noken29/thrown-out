using System.Collections.Generic;
using UnityEngine;

namespace Core.Noise
{
    [DisallowMultipleComponent]
    public sealed class NoiseSource : MonoBehaviour
    {
        private static readonly List<NoiseSource> ActiveSources = new();

        [SerializeField]
        private Transform targetPoint;

        [SerializeField, Min(0f)]
        private float idleSignalStrength = 0.25f;

        [SerializeField]
        private bool activityContributesToThreat = true;

        public Transform TargetTransform => targetPoint != null ? targetPoint : transform;
        public Vector2 Position => TargetTransform.position;
        public float ActivityNoise { get; private set; }
        public float SignalStrength => idleSignalStrength + ActivityNoise;
        public float ThreatContribution => activityContributesToThreat ? ActivityNoise : 0f;

        private void OnEnable()
        {
            ActiveSources.RemoveAll(source => source == null);

            if (!ActiveSources.Contains(this))
                ActiveSources.Add(this);
        }

        private void OnDisable()
        {
            ActiveSources.Remove(this);
            ActivityNoise = 0f;
        }

        public void SetActivityNoise(float value)
        {
            ActivityNoise = Mathf.Max(0f, value);
        }

        public static float GetTotalThreatNoise()
        {
            float total = 0f;

            for (int index = ActiveSources.Count - 1; index >= 0; index--)
            {
                NoiseSource source = ActiveSources[index];

                if (source == null)
                {
                    ActiveSources.RemoveAt(index);
                    continue;
                }

                if (source.isActiveAndEnabled)
                    total += source.ThreatContribution;
            }

            return total;
        }

        public static NoiseSource FindBestFor(
            Vector2 listenerPosition,
            NoiseSource currentSource,
            float switchAdvantage,
            float distanceFloor)
        {
            float safeDistanceFloor = Mathf.Max(0.1f, distanceFloor);
            float bestScore = 0f;
            NoiseSource bestSource = null;

            for (int index = ActiveSources.Count - 1; index >= 0; index--)
            {
                NoiseSource candidate = ActiveSources[index];

                if (candidate == null)
                {
                    ActiveSources.RemoveAt(index);
                    continue;
                }

                if (!candidate.isActiveAndEnabled || candidate.SignalStrength <= 0f)
                    continue;

                float score = candidate.GetPerceivedStrength(
                    listenerPosition,
                    safeDistanceFloor);

                if (score <= bestScore)
                    continue;

                bestScore = score;
                bestSource = candidate;
            }

            if (currentSource == null ||
                !currentSource.isActiveAndEnabled ||
                currentSource.SignalStrength <= 0f ||
                bestSource == currentSource)
            {
                return bestSource;
            }

            float currentScore = currentSource.GetPerceivedStrength(
                listenerPosition,
                safeDistanceFloor);
            float requiredScore = currentScore * (1f + Mathf.Max(0f, switchAdvantage));

            return bestScore > requiredScore ? bestSource : currentSource;
        }

        private float GetPerceivedStrength(Vector2 listenerPosition, float distanceFloor)
        {
            float squaredDistance = (Position - listenerPosition).sqrMagnitude;
            return SignalStrength / (squaredDistance + distanceFloor * distanceFloor);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            ActiveSources.Clear();
        }
    }
}
