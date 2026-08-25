using Arena.Cell;
using Balance;
using Core.Noise;
using UnityEngine;

namespace Drones
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NoiseSource))]
    public sealed class MiningDrone : DroneAgent
    {
        [Header("Mining")]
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

        private ResourceCell target;
        private ResourceType? cargoType;
        private int? reservedVeinId;
        private int cargoAmount;
        private float miningProgress;
        private float timeUntilResourceSearch;
        private float orbitAngle;
        private MiningDroneState state;
        private bool recalled;

        public int CargoAmount => cargoAmount;
        public int CargoCapacity => Mathf.Max(
            1,
            GameBalanceConfig.Current.Mining.droneCargoCapacity);
        public ResourceType? CargoType => cargoType;

        private float MiningPower => Mathf.Max(
            0f,
            GameBalanceConfig.Current.Mining.DroneMiningPower);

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

        public void SetRecalled(bool value)
        {
            if (recalled == value || IsDead)
                return;

            recalled = value;

            if (!recalled)
            {
                if (state == MiningDroneState.Docked)
                {
                    SetStoredAtHome(false);
                    EnterOrbit(0f);
                    return;
                }

                if (state == MiningDroneState.Orbiting)
                    timeUntilResourceSearch = 0f;

                return;
            }

            ReleaseVeinReservation();

            if (state != MiningDroneState.Docked &&
                state != MiningDroneState.Returning)
            {
                BeginReturn(false);
            }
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

            if (state == MiningDroneState.Docked)
            {
                TryUnloadCargo();
                return;
            }

            UpdateHomeProtection();

            if (recalled &&
                state != MiningDroneState.Returning &&
                state != MiningDroneState.Docked)
            {
                BeginReturn(true);
            }

            if (ShouldReturnToMovingBase())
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
                cargoAmount >= CargoCapacity)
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
            miningProgress += MiningPower / density * deltaTime;
            int completedUnits = Mathf.FloorToInt(miningProgress);

            if (completedUnits <= 0)
                return;

            int freeCargoSpace = CargoCapacity - cargoAmount;
            int requestedAmount = Mathf.Min(completedUnits, freeCargoSpace);
            int extractedAmount = target.ExtractUpTo(requestedAmount);
            miningProgress = Mathf.Max(0f, miningProgress - completedUnits);

            if (extractedAmount > 0)
            {
                cargoType = target.Type;
                cargoAmount += extractedAmount;
            }

            if (target.IsDepleted || cargoAmount >= CargoCapacity)
                BeginReturn(false);
        }

        private void TickReturnFlight()
        {
            if (!FlyTowards(Context.HomePoint.position, unloadingDistance))
                return;

            TryUnloadCargo();

            if (recalled)
                EnterDocked();
            else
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

            if (recalled || cargoAmount > 0)
                return;

            timeUntilResourceSearch -= Time.fixedDeltaTime;

            if (timeUntilResourceSearch <= 0f)
                TryStartMiningTrip();
        }

        private void TryStartMiningTrip()
        {
            if (cargoAmount > 0)
                return;

            ResourceType preferredType =
                Context.HomeBay.SelectedMiningResource;

            if (TryStartMiningTrip(preferredType))
                return;

            ResourceType fallbackType = preferredType == ResourceType.Metal
                ? ResourceType.Echolith
                : ResourceType.Metal;

            if (TryStartMiningTrip(fallbackType))
                return;

            ReleaseVeinReservation();
            EnterOrbit(resourceSearchInterval);
        }

        private bool TryStartMiningTrip(ResourceType resourceType)
        {
            if (Context.HomeStorage.GetFreeSpace(resourceType) <= 0)
                return false;

            if (TryResumeReservedVein(resourceType))
                return true;

            ReleaseVeinReservation();

            bool found = Context.Arena.TryReserveClosestVein(
                Context.HomePoint.position,
                maximumOperatingDistance,
                resourceType,
                this,
                out target);

            if (!found)
                return false;

            reservedVeinId = target.VeinId;
            state = MiningDroneState.FlyingToResource;
            SetHomeProtection(false);
            return true;
        }

        private bool TryResumeReservedVein(ResourceType selectedType)
        {
            if (!reservedVeinId.HasValue ||
                !Context.Arena.TryFindClosestResourceInVein(
                    reservedVeinId.Value,
                    Context.HomePoint.position,
                    this,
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

            ReleaseVeinReservation();
            EnterOrbit(0f);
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

        private void EnterDocked()
        {
            target = null;
            state = MiningDroneState.Docked;
            timeUntilResourceSearch = 0f;
            SetWorkingVisual(false);
            SetMiningNoise(0f);
            miningProgress = 0f;
            SetStoredAtHome(true);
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
                MiningPower *
                GameBalanceConfig.Current.Mining.noisePerMiningPower *
                multiplier);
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
            Orbiting,
            Docked
        }
    }
}
