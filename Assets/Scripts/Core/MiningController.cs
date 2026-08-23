using Arena.Cell;
using UnityEngine;

namespace Core
{
    public sealed class MiningController : MonoBehaviour
    {
        [SerializeField, Min(0f)]
        private float miningPower = 20f;

        [SerializeField]
        private ResourceStorage outputStorage;

        [SerializeField]
        private MiningTargetProvider targetProvider;

        private ResourceCell _currentTarget;
        private float _miningProgress;
        private bool _miningRequested;

        public bool IsMining { get; private set; }
        public float MiningPower => miningPower;
        public ResourceType CurrentResourceType => _currentTarget?.Type;

        public event System.Action<bool> MiningStateChanged;
        public event System.Action<ResourceType, int> BatchMined;

        public void SetMining(bool value)
        {
            _miningRequested = value;

            if (!value)
                StopMining();
        }

        private void Update()
        {
            if (!_miningRequested ||
                !targetProvider.TryGetTarget(out ResourceCell target) ||
                target.IsDepleted ||
                outputStorage.GetFreeSpace(target.Type) <= 0)
            {
                StopMining();
                return;
            }

            if (!ReferenceEquals(_currentTarget, target))
            {
                _currentTarget = target;
                _miningProgress = 0f;
            }

            SetMiningState(true);

            float density = Mathf.Max(1f, target.Type.Density);
            float effectiveSpeed = miningPower / density;
            _miningProgress += effectiveSpeed * Time.deltaTime;

            int completedUnits = Mathf.FloorToInt(_miningProgress);

            if (completedUnits <= 0)
                return;

            int transferredAmount = ResourceTransfer.Move(
                target,
                outputStorage,
                completedUnits);

            // Completed work is consumed even when the storage or deposit limits the batch.
            // This prevents an instant resource burst after storage space becomes available.
            _miningProgress = Mathf.Max(0f, _miningProgress - completedUnits);

            if (transferredAmount > 0)
                BatchMined?.Invoke(target.Type, transferredAmount);

            if (target.IsDepleted || outputStorage.GetFreeSpace(target.Type) <= 0)
                StopMining();
        }

        private void OnDisable()
        {
            _miningRequested = false;
            StopMining();
        }

        private void StopMining()
        {
            _currentTarget = null;
            _miningProgress = 0f;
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
