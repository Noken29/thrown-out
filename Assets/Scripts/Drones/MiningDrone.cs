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

        [Tooltip("The base mines with power 10, so 5 is twice slower.")]
        [SerializeField, Min(0f)]
        private float miningPower = 5f;

        [SerializeField, Min(1f)]
        private float maximumOperatingDistance = 14f;

        [SerializeField, Min(0.1f)]
        private float resourceSearchInterval = 1f;

        [SerializeField, Min(0.05f)]
        private float landingDistance = 0.2f;

        [SerializeField, Min(0.05f)]
        private float unloadingDistance = 0.45f;

        [Header("Home orbit")]
        [SerializeField, Min(0.1f)]
        private float orbitRadius = 1.5f;

        [SerializeField, Min(1f)]
        private float orbitAngularSpeed = 75f;

        [SerializeField, Min(0.1f)]
        private float homeProtectionRadius = 2.25f;

        [Header("Noise")]
        [SerializeField]
        private NoiseSource noiseSource;

        [SerializeField, Min(0f)]
        private float noisePerMiningPower = 0.15f;

        private ResourceCell target;
        private ResourceType? cargoType;
        private int? reservedVeinId;
        private int cargoAmount;
        private float miningProgress;
        private float timeUntilResourceSearch;
        private float orbitAngle;
        private MiningDroneState state;

        public int CargoAmount => cargoAmount;
        public int CargoCapacity => cargoCapacity;
        public ResourceType? CargoType => cargoType;

        protected override void Awake()
        {
            base.Awake();

            if (noiseSource == null)
                noiseSource = GetComponent<NoiseSource>();
        }

        protected override void OnLaunched()
        {
            orbitAngle = Random.Range(0f, 360f);
            EnterOrbit(0f);
        }

        private void Update()
        {
            if (!IsDead && state == MiningDroneState.Mining)
                TickMining(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            if (IsDead || Context.HomePoint == null)
                return;

            UpdateHomeProtection();

            if (ShouldReturnToMovingBase())
                BeginReturn(true);

            if (ShouldChangeResourceOrder())
                BeginReturn(true);

            switch (state)
            {
                case MiningDroneState.FlyingToResource:
                    TickFlightToResource();
                    break;

                case MiningDroneState.Mining:
                    StopFlight();
                    break;

                case MiningDroneState.Returning:
                    TickReturnFlight();
                    break;

                case MiningDroneState.Orbiting:
                    TickHomeOrbit();
                    break;
            }
        }

        private void TickFlightToResource()
        {
            if (target == null || target.IsDepleted)
            {
                HandleUnavailableTarget();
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
                BeginReturn(false);
                return;
            }

            if (cargoType.HasValue && cargoType.Value != target.Type)
            {
                BeginReturn(true);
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
                BeginReturn(false);
        }

        private void TickReturnFlight()
        {
            if (!FlyTowards(Context.HomePoint.position, unloadingDistance))
                return;

            TryUnloadCargo();
            EnterOrbit(resourceSearchInterval);
        }

        private void TickHomeOrbit()
        {
            TryUnloadCargo();

            orbitAngle = Mathf.Repeat(
                orbitAngle + orbitAngularSpeed * Time.fixedDeltaTime,
                360f);

            float radians = orbitAngle * Mathf.Deg2Rad;
            Vector2 orbitOffset = new Vector2(
                Mathf.Cos(radians),
                Mathf.Sin(radians)) * orbitRadius;

            FlyTowards(
                (Vector2)Context.HomePoint.position + orbitOffset,
                0.1f);

            if (cargoAmount > 0)
                return;

            timeUntilResourceSearch -= Time.fixedDeltaTime;

            if (timeUntilResourceSearch <= 0f)
                TryStartMiningTrip();
        }

        private void TryStartMiningTrip()
        {
            if (cargoAmount > 0)
                return;

            ResourceType selectedType =
                Context.HomeBay.SelectedMiningResource;

            if (Context.HomeStorage.GetFreeSpace(selectedType) <= 0)
            {
                timeUntilResourceSearch = resourceSearchInterval;
                return;
            }

            if (TryResumeReservedVein(selectedType))
                return;

            ReleaseVeinReservation();

            bool found = Context.Arena.TryReserveClosestVein(
                Context.HomePoint.position,
                maximumOperatingDistance,
                selectedType,
                this,
                out target);

            if (!found)
            {
                EnterOrbit(resourceSearchInterval);
                return;
            }

            reservedVeinId = target.VeinId;
            state = MiningDroneState.FlyingToResource;
            SetHomeProtection(false);
        }

        private bool TryResumeReservedVein(ResourceType selectedType)
        {
            if (!reservedVeinId.HasValue ||
                !Context.Arena.TryFindClosestResourceInVein(
                    reservedVeinId.Value,
                    Context.HomePoint.position,
                    out ResourceCell candidate) ||
                candidate.Type != selectedType)
            {
                return false;
            }

            Vector3 candidatePosition =
                Context.Arena.GetCellCenterWorld(candidate.Position);

            if (Vector2.Distance(
                    Context.HomePoint.position,
                    candidatePosition) > maximumOperatingDistance)
            {
                return false;
            }

            target = candidate;
            state = MiningDroneState.FlyingToResource;
            SetHomeProtection(false);
            return true;
        }

        private void HandleUnavailableTarget()
        {
            target = null;

            if (cargoAmount > 0)
            {
                BeginReturn(false);
                return;
            }

            ResourceType selectedType =
                Context.HomeBay.SelectedMiningResource;

            if (TryResumeReservedVein(selectedType))
                return;

            ReleaseVeinReservation();
            EnterOrbit(resourceSearchInterval);
        }

        private void BeginReturn(bool releaseReservation)
        {
            target = null;
            SetWorkingVisual(false);
            SetMiningNoise(0f);
            miningProgress = 0f;

            if (releaseReservation)
                ReleaseVeinReservation();

            state = MiningDroneState.Returning;
        }

        private void EnterOrbit(float searchDelay)
        {
            target = null;
            state = MiningDroneState.Orbiting;
            timeUntilResourceSearch = Mathf.Max(0f, searchDelay);
            SetWorkingVisual(false);
            SetMiningNoise(0f);
            miningProgress = 0f;
        }

        private void TryUnloadCargo()
        {
            if (cargoAmount <= 0 || !cargoType.HasValue)
            {
                ClearCargo();
                return;
            }

            int unloaded = Context.HomeStorage.AddUpTo(
                cargoType.Value,
                cargoAmount);
            cargoAmount -= unloaded;

            if (cargoAmount <= 0)
                ClearCargo();
        }

        private bool ShouldReturnToMovingBase()
        {
            if (state == MiningDroneState.Returning ||
                state == MiningDroneState.Orbiting)
            {
                return false;
            }

            return Vector2.Distance(
                       Position,
                       Context.HomePoint.position) >
                   maximumOperatingDistance;
        }

        private bool ShouldChangeResourceOrder()
        {
            if (state == MiningDroneState.Returning ||
                state == MiningDroneState.Orbiting ||
                target == null)
            {
                return false;
            }

            return target.Type != Context.HomeBay.SelectedMiningResource;
        }

        private void UpdateHomeProtection()
        {
            bool isNearHome = Vector2.Distance(
                                  Position,
                                  Context.HomePoint.position) <=
                              homeProtectionRadius;
            SetHomeProtection(isNearHome);
        }

        private void RefreshNoise()
        {
            float multiplier = target?.Type.GetNoiseMultiplier() ?? 1f;
            SetMiningNoise(
                miningPower * noisePerMiningPower * multiplier);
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

        private void ReleaseVeinReservation()
        {
            if (!reservedVeinId.HasValue || Context.Arena == null)
                return;

            Context.Arena.ReleaseVeinReservation(
                reservedVeinId.Value,
                this);
            reservedVeinId = null;
        }

        protected override void OnDestroy()
        {
            ReleaseVeinReservation();
            SetMiningNoise(0f);
            base.OnDestroy();
        }

        private enum MiningDroneState
        {
            FlyingToResource,
            Mining,
            Returning,
            Orbiting
        }
    }
}
