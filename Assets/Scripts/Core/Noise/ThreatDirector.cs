using UnityEngine;

namespace Core.Noise
{
    [DisallowMultipleComponent]
    public sealed class ThreatDirector : MonoBehaviour
    {
        [SerializeField, Min(0f)]
        private float initialTimeThreat;

        [SerializeField, Min(0f)]
        private float timeThreatPerSecond = 0.01f;

        [SerializeField, Min(0f)]
        private float noiseThreatMultiplier = 1f;

        [SerializeField, Min(0f)]
        private float noiseRiseSpeed = 8f;

        [SerializeField, Min(0f)]
        private float noiseFallSpeed = 12f;

        [SerializeField, Min(0.1f)]
        private float maximumThreat = 100f;

        public float TimeThreat { get; private set; }
        public float CurrentNoise { get; private set; }
        public float NoiseThreat { get; private set; }
        public float TotalThreat => Mathf.Min(maximumThreat, TimeThreat + NoiseThreat);

        public event System.Action<float> ThreatChanged;

        private float lastReportedThreat;
        private float lastReportedNoise;

        private void Awake()
        {
            TimeThreat = Mathf.Clamp(initialTimeThreat, 0f, maximumThreat);
            lastReportedThreat = TotalThreat;
            lastReportedNoise = CurrentNoise;
        }

        private void Update()
        {
            TimeThreat = Mathf.Min(
                maximumThreat,
                TimeThreat + timeThreatPerSecond * Time.deltaTime);

            CurrentNoise = NoiseSource.GetTotalThreatNoise();
            float targetNoiseThreat = CurrentNoise * noiseThreatMultiplier;
            float responseSpeed = targetNoiseThreat > NoiseThreat
                ? noiseRiseSpeed
                : noiseFallSpeed;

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

        private void OnValidate()
        {
            maximumThreat = Mathf.Max(0.1f, maximumThreat);
            initialTimeThreat = Mathf.Clamp(initialTimeThreat, 0f, maximumThreat);
        }
    }
}
