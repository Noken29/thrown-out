using Arena.Cell;
using Balance;
using UnityEngine;

namespace Core.Noise
{
    [RequireComponent(typeof(MiningController), typeof(NoiseSource))]
    public sealed class MiningNoiseEmitter : MonoBehaviour
    {
        [SerializeField]
        private MiningController miningController;

        [SerializeField]
        private NoiseSource noiseSource;

        private void Awake()
        {
            if (miningController == null)
                miningController = GetComponent<MiningController>();

            if (noiseSource == null)
                noiseSource = GetComponent<NoiseSource>();
        }

        private void OnEnable()
        {
            miningController.MiningStateChanged += OnMiningStateChanged;
            RefreshNoise();
        }

        private void OnDisable()
        {
            if (miningController != null)
                miningController.MiningStateChanged -= OnMiningStateChanged;

            if (noiseSource != null)
                noiseSource.SetActivityNoise(0f);
        }

        private void OnMiningStateChanged(bool isMining)
        {
            RefreshNoise();
        }

        private void RefreshNoise()
        {
            if (noiseSource == null || miningController == null || !miningController.IsMining)
            {
                noiseSource?.SetActivityNoise(0f);
                return;
            }

            float resourceMultiplier = miningController.CurrentResourceType?.GetNoiseMultiplier() ?? 1f;
            float noise = miningController.MiningPower *
                          GameBalanceConfig.Current.Mining.noisePerMiningPower *
                          resourceMultiplier;
            noiseSource.SetActivityNoise(noise);
        }
    }
}
