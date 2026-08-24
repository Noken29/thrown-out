using Arena.Cell;
using Core.Noise;
using UnityEngine;

namespace Drones
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NoiseSource))]
    public sealed class MiningDrone : DroneAgent
    {
        [Header("Mining")]
        [SerializeField, Min(1)]
        private int cargoCapacity = 10;

        [Tooltip("The base currently mines with power 10, so 5 is twice slower.")]
        [SerializeField, Min(0f)]
        private float miningPower = 5f;

        [SerializeField, Min(1)]
        private int resourceSearchRadius = 64;

        [SerializeField, Min(0.1f)]
        private float resourceSearchInterval = 1f;

        [SerializeField, Min(0.05f)]
        private float landingDistance = 0.2f;

        [SerializeField, Min(0.05f)]
        private float unloadingDistance = 0.45f;

        [Header("Noise")]
        [SerializeField]
        private NoiseSource noiseSource;

        [SerializeField, Min(0f)]
        private float noisePerMiningPower = 0.15f;

        private ResourceCell target;
        private ResourceType? cargoType;
        private int cargoAmount;
        private float miningProgress;
        private float timeUntilResourceSearch;
        private MiningDroneState state;

        public int CargoAmount => cargoAmount;
        public int CargoCapacity => cargoCapacity;

        protected override void Awake()
        {
            base.Awake();

            if (noiseSource == null)
                noiseSource = GetComponent<NoiseSource>();
        }

        protected override void OnLaunched()
        {
            SearchForResource();
        }

        private void Update()
        {
            if (!IsDead && state == MiningDroneState.Mining)
                TickMining(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            if (IsDead)
                return;

            switch (state)
            {
                case MiningDroneState.Searching:
                    StopFlight();
                    timeUntilResourceSearch -= Time.fixedDeltaTime;

                    if (timeUntilResourceSearch <= 0f)
                        SearchForResource();
                    break;

                case MiningDroneState.FlyingToResource:
                    TickFlightToResource();
                    break;

                case MiningDroneState.Mining:
                    StopFlight();
                    break;

                case MiningDroneState.Returning:
                    TickReturnFlight();
                    break;
            }
        }

        private void TickFlightToResource()
        {
            if (target == null || target.IsDepleted)
            {
                BeginReturnOrSearch();
                return;
            }

            Vector3 destination =
                Context.Arena.GetCellCenterWorld(target.Position);

            if (!FlyTowards(destination, landingDistance))
                return;

            state = MiningDroneState.Mining;
            miningProgress = 0f;
            SetWorkingVisual(true);
            RefreshNoise();
        }

        private void TickMining(float deltaTime)
        {
            if (target == null || target.IsDepleted ||
                cargoAmount >= cargoCapacity)
            {
                BeginReturnOrSearch();
                return;
            }

            float density = Mathf.Max(1f, target.Type.GetDensity());
            miningProgress += miningPower / density * deltaTime;
            int completedUnits = Mathf.FloorToInt(miningProgress);

            if (completedUnits <= 0)
                return;

            int freeCargoSpace = cargoCapacity - cargoAmount;
            int requestedAmount = Mathf.Min(completedUnits, freeCargoSpace);
            int extractedAmount = target.ExtractUpTo(requestedAmount);
            miningProgress = Mathf.Max(0f, miningProgress - completedUnits);

            if (extractedAmount > 0)
            {
                cargoType = target.Type;
                cargoAmount += extractedAmount;
            }

            if (target.IsDepleted || cargoAmount >= cargoCapacity)
                BeginReturnOrSearch();
        }

        private void TickReturnFlight()
        {
            if (Context.HomePoint == null)
                return;

            if (!FlyTowards(Context.HomePoint.position, unloadingDistance))
                return;

            TryUnload();
        }

        private void TryUnload()
        {
            StopFlight();

            if (cargoAmount <= 0 || !cargoType.HasValue)
            {
                ClearCargo();
                SearchForResource();
                return;
            }

            int unloaded = Context.HomeStorage.AddUpTo(
                cargoType.Value,
                cargoAmount);
            cargoAmount -= unloaded;

            if (cargoAmount > 0)
                return;

            ClearCargo();
            SearchForResource();
        }

        private void SearchForResource()
        {
            SetWorkingVisual(false);
            SetMiningNoise(0f);
            miningProgress = 0f;

            bool found = Context.Arena.TryFindClosestResource(
                transform.position,
                resourceSearchRadius,
                CanCollect,
                out target);

            state = found
                ? MiningDroneState.FlyingToResource
                : MiningDroneState.Searching;
            timeUntilResourceSearch = found
                ? 0f
                : resourceSearchInterval;
        }

        private bool CanCollect(ResourceCell resource)
        {
            return !resource.IsDepleted &&
                   Context.HomeStorage.GetFreeSpace(resource.Type) > 0;
        }

        private void BeginReturnOrSearch()
        {
            target = null;
            SetWorkingVisual(false);
            SetMiningNoise(0f);
            miningProgress = 0f;

            state = cargoAmount > 0
                ? MiningDroneState.Returning
                : MiningDroneState.Searching;
        }

        private void RefreshNoise()
        {
            float multiplier = target?.Type.GetNoiseMultiplier() ?? 1f;
            SetMiningNoise(miningPower * noisePerMiningPower * multiplier);
        }

        private void SetMiningNoise(float value)
        {
            noiseSource?.SetActivityNoise(value);
        }

        private void ClearCargo()
        {
            cargoAmount = 0;
            cargoType = null;
        }

        protected override void OnDestroy()
        {
            SetMiningNoise(0f);
            base.OnDestroy();
        }

        private enum MiningDroneState
        {
            Searching,
            FlyingToResource,
            Mining,
            Returning
        }
    }
}
