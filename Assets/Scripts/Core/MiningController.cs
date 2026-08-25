using Arena.Cell;
using Balance;
using UnityEngine;

namespace Core
{
    [DisallowMultipleComponent]
    public sealed class MiningController : MonoBehaviour
    {
        [SerializeField]
        private ResourceStorage outputStorage;

        [SerializeField]
        private MiningTargetProvider targetProvider;

        private ResourceCell currentTarget;
        private float miningProgress;
        private bool miningRequested;

        public bool IsMining { get; private set; }
        public float MiningPower => Mathf.Max(
            0f,
            GameBalanceConfig.Current.Mining.baseMiningPower);
        public ResourceType? CurrentResourceType => currentTarget?.Type;

        public event System.Action<bool> MiningStateChanged;
        public event System.Action<ResourceType, int> BatchMined;

        private void Awake()
        {
            if (outputStorage != null && targetProvider != null)
                return;

            Debug.LogError(
                $"{nameof(MiningController)} needs an output storage and " +
                "a mining target provider.",
                this);
            enabled = false;
        }

        public void SetMining(bool value)
        {
            miningRequested = value;

            if (!value)
                StopMining();
        }

        private void Update()
        {
            if (!miningRequested ||
                !targetProvider.TryGetTarget(out ResourceCell target) ||
                target.IsDepleted ||
                outputStorage.GetFreeSpace(target.Type) <= 0)
            {
                StopMining();
                return;
            }

            if (!ReferenceEquals(currentTarget, target))
            {
                currentTarget = target;
                miningProgress = 0f;
            }

            SetMiningState(true);

            float density = Mathf.Max(1f, target.Type.GetDensity());
            float effectiveSpeed = MiningPower / density;
            miningProgress += effectiveSpeed * Time.deltaTime;

            int completedUnits = Mathf.FloorToInt(miningProgress);

            if (completedUnits <= 0)
                return;

            int transferredAmount = ResourceTransfer.Move(
                target,
                outputStorage,
                completedUnits);

            // Completed work is consumed even when the storage or deposit limits the batch.
            // This prevents an instant resource burst after storage space becomes available.
            miningProgress = Mathf.Max(0f, miningProgress - completedUnits);

            if (transferredAmount > 0)
                BatchMined?.Invoke(target.Type, transferredAmount);

            if (target.IsDepleted || outputStorage.GetFreeSpace(target.Type) <= 0)
                StopMining();
        }

        private void OnDisable()
        {
            miningRequested = false;
            StopMining();
        }

        private void StopMining()
        {
            currentTarget = null;
            miningProgress = 0f;
            SetMiningState(false);
        }

        private void SetMiningState(bool value)
        {
            if (IsMining == value)
                return;

            IsMining = value;
            MiningStateChanged?.Invoke(value);
        }
    }
}
