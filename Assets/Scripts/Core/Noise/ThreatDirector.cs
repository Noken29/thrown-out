using Balance;
using UnityEngine;

namespace Core.Noise
{
    [DisallowMultipleComponent]
    public sealed class ThreatDirector : MonoBehaviour
    {
        public float TimeThreat { get; private set; }
        public float CurrentNoise { get; private set; }
        public float NoiseThreat { get; private set; }
        public float TotalThreat => Mathf.Min(
            MaximumThreat,
            TimeThreat + NoiseThreat);
        public float MaximumThreat => Mathf.Max(
            0.1f,
            GameBalanceConfig.Current.Threat.maximumThreat);
        public float NormalizedThreat => Mathf.Clamp01(
            TotalThreat / MaximumThreat);

        public event System.Action<float> ThreatChanged;

        private float lastReportedThreat;
        private float lastReportedNoise;

        private void Awake()
        {
            TimeThreat = Mathf.Clamp(
                GameBalanceConfig.Current.Threat.initialTimeThreat,
                0f,
                MaximumThreat);
            lastReportedThreat = TotalThreat;
            lastReportedNoise = CurrentNoise;
        }

        private void Update()
        {
            TimeThreat = Mathf.Min(
                MaximumThreat,
                TimeThreat +
                GameBalanceConfig.Current.Threat.timeThreatPerSecond *
                Time.deltaTime);

            CurrentNoise = NoiseSource.GetTotalThreatNoise();
            ThreatBalance threat = GameBalanceConfig.Current.Threat;
            float targetNoiseThreat =
                CurrentNoise * threat.noiseThreatMultiplier;
            float responseSpeed = targetNoiseThreat > NoiseThreat
                ? threat.noiseRiseSpeed
                : threat.noiseFallSpeed;

            NoiseThreat = Mathf.MoveTowards(
                NoiseThreat,
                targetNoiseThreat,
                responseSpeed * Time.deltaTime);

            if (Mathf.Abs(lastReportedThreat - TotalThreat) >= 0.05f ||
                Mathf.Abs(lastReportedNoise - CurrentNoise) >= 0.05f)
            {
                lastReportedThreat = TotalThreat;
                lastReportedNoise = CurrentNoise;
                ThreatChanged?.Invoke(TotalThreat);
            }
        }

    }
}
