using System;
using System.Collections.Generic;
using Arena;
using Arena.Cell;
using Balance;
using Core;
using UnityEngine;

namespace Drones
{
    [DisallowMultipleComponent]
    public sealed class DroneBay : MonoBehaviour
    {
        [Header("Module dependencies")]
        [SerializeField]
        private ArenaController arena;

        [SerializeField]
        private ResourceStorage homeStorage;

        [SerializeField]
        private Transform launchPoint;

        [SerializeField]
        private Transform droneContainer;

        [Header("Mining orders")]
        [SerializeField]
        private ResourceType selectedMiningResource = ResourceType.Metal;

        [Header("Blueprints")]
        [SerializeField]
        private List<DroneBlueprint> blueprints = new();

        private readonly HashSet<DroneAgent> activeDrones = new();
        private readonly Queue<DroneBlueprint> pendingOrders = new();
        private readonly Dictionary<DroneType, DroneBlueprint> blueprintByType = new();
        private readonly Dictionary<ResourceType, int> transactionCosts = new();

        private DroneBlueprint currentProduction;
        private float productionElapsed;
        private bool miningDronesRecalled;

        public int ActiveDroneCount => activeDrones.Count;
        public int MaximumActiveDrones => Mathf.Max(
            1,
            GameBalanceConfig.Current.Economy.maximumActiveDrones);
        public int PendingOrderCount =>
            pendingOrders.Count + (currentProduction != null ? 1 : 0);
        public int ReservedDroneCount => ActiveDroneCount + PendingOrderCount;
        public bool IsProducing => currentProduction != null;
        public DroneType? CurrentProductionType => currentProduction?.Type;
        public float ProductionProgress01 => currentProduction == null
            ? 0f
            : Mathf.Clamp01(
                productionElapsed / GetProductionDuration(
                    currentProduction.Type));
        public ResourceType SelectedMiningResource => selectedMiningResource;
        public bool MiningDronesRecalled => miningDronesRecalled;

        public event Action<int, int> ActiveCountChanged;
        public event Action StateChanged;
        public event Action<ResourceType> MiningResourceChanged;

        private void Awake()
        {
            BuildBlueprintCache();

            if (arena == null || homeStorage == null || launchPoint == null ||
                blueprintByType.Count == 0)
            {
                Debug.LogError(
                    $"{nameof(DroneBay)} needs arena, storage, launch point " +
                    "and at least one valid blueprint.",
                    this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (currentProduction == null)
            {
                BeginNextProduction();
                return;
            }

            productionElapsed += Time.deltaTime;
            StateChanged?.Invoke();

            if (productionElapsed >= GetProductionDuration(
                    currentProduction.Type))
                CompleteCurrentProduction();
        }

        public bool TryOrder(DroneType type)
        {
            if (!enabled || ReservedDroneCount >= MaximumActiveDrones ||
                !blueprintByType.TryGetValue(type, out DroneBlueprint blueprint))
            {
                return false;
            }

            if (!TryPayFor(blueprint))
                return false;

            pendingOrders.Enqueue(blueprint);
            BeginNextProduction();
            StateChanged?.Invoke();
            return true;
        }

        // Compatibility alias for older scene or UI code.
        public bool TryDeploy(DroneType type) => TryOrder(type);

        public void CycleMiningResource()
        {
            selectedMiningResource = selectedMiningResource == ResourceType.Metal
                ? ResourceType.Echolith
                : ResourceType.Metal;

            MiningResourceChanged?.Invoke(selectedMiningResource);
            StateChanged?.Invoke();
        }

        public void ToggleMiningDroneRecall()
        {
            SetMiningDronesRecalled(!miningDronesRecalled);
        }

        public void SetMiningDronesRecalled(bool recalled)
        {
            if (miningDronesRecalled == recalled)
                return;

            miningDronesRecalled = recalled;

            foreach (DroneAgent drone in activeDrones)
            {
                if (drone is MiningDrone miningDrone)
                    miningDrone.SetRecalled(recalled);
            }

            StateChanged?.Invoke();
        }

        public int GetMetalCost(DroneType type)
        {
            return GetResourceCost(type, ResourceType.Metal);
        }

        public int GetResourceCost(
            DroneType type,
            ResourceType resourceType)
        {
            EnsureBlueprintCache();
            return blueprintByType.ContainsKey(type)
                ? GetConfiguredCost(type, resourceType)
                : 0;
        }

        public float GetProductionDuration(DroneType type)
        {
            EnsureBlueprintCache();
            return blueprintByType.ContainsKey(type)
                ? GetConfiguredProductionDuration(type)
                : 0f;
        }

        private void BeginNextProduction()
        {
            if (currentProduction != null || pendingOrders.Count == 0)
                return;

            currentProduction = pendingOrders.Dequeue();
            productionElapsed = 0f;
            StateChanged?.Invoke();
        }

        private void CompleteCurrentProduction()
        {
            DroneBlueprint completedBlueprint = currentProduction;
            currentProduction = null;
            productionElapsed = 0f;

            if (!TrySpawn(completedBlueprint))
                Refund(completedBlueprint);

            BeginNextProduction();
            StateChanged?.Invoke();
        }

        private bool TrySpawn(DroneBlueprint blueprint)
        {
            DroneAgent drone = null;

            try
            {
                drone = Instantiate(
                    blueprint.Prefab,
                    launchPoint.position,
                    launchPoint.rotation,
                    droneContainer);

                activeDrones.Add(drone);
                drone.Released += OnDroneReleased;
                drone.Initialize(new DroneLaunchContext(
                    launchPoint,
                    homeStorage,
                    arena,
                    this));

                if (drone is MiningDrone miningDrone)
                    miningDrone.SetRecalled(miningDronesRecalled);
            }
            catch (Exception exception)
            {
                if (drone != null)
                {
                    drone.Released -= OnDroneReleased;
                    activeDrones.Remove(drone);
                    Destroy(drone.gameObject);
                }

                Debug.LogException(exception, this);
                return false;
            }

            ActiveCountChanged?.Invoke(
                activeDrones.Count,
                MaximumActiveDrones);
            StateChanged?.Invoke();
            return true;
        }

        private bool TryPayFor(DroneBlueprint blueprint)
        {
            BuildTransactionCosts(blueprint);
            return transactionCosts.Count > 0 &&
                   homeStorage.TryRemove(transactionCosts);
        }

        private void Refund(DroneBlueprint blueprint)
        {
            BuildTransactionCosts(blueprint);

            foreach (KeyValuePair<ResourceType, int> cost in transactionCosts)
                homeStorage.AddUpTo(cost.Key, cost.Value);
        }

        private void BuildTransactionCosts(DroneBlueprint blueprint)
        {
            transactionCosts.Clear();

            AddTransactionCost(
                ResourceType.Metal,
                GetConfiguredCost(
                    blueprint.Type,
                    ResourceType.Metal));
            AddTransactionCost(
                ResourceType.Echolith,
                GetConfiguredCost(
                    blueprint.Type,
                    ResourceType.Echolith));
        }

        private void AddTransactionCost(ResourceType type, int amount)
        {
            if (amount > 0)
                transactionCosts[type] = amount;
        }

        private void OnDestroy()
        {
            foreach (DroneAgent drone in activeDrones)
            {
                if (drone != null)
                    drone.Released -= OnDroneReleased;
            }

            activeDrones.Clear();
            pendingOrders.Clear();
        }

        private void OnDroneReleased(DroneAgent drone)
        {
            if (drone != null)
                drone.Released -= OnDroneReleased;

            if (!activeDrones.Remove(drone))
                return;

            ActiveCountChanged?.Invoke(
                activeDrones.Count,
                MaximumActiveDrones);
            StateChanged?.Invoke();
        }

        private static int GetConfiguredCost(
            DroneType type,
            ResourceType resourceType)
        {
            EconomyBalance economy = GameBalanceConfig.Current.Economy;

            return (type, resourceType) switch
            {
                (DroneType.Mining, ResourceType.Metal) =>
                    Mathf.Max(0, economy.miningDroneMetalCost),
                (DroneType.Mining, ResourceType.Echolith) =>
                    Mathf.Max(0, economy.miningDroneEcholithCost),
                (DroneType.Explosive, ResourceType.Metal) =>
                    Mathf.Max(0, economy.explosiveDroneMetalCost),
                (DroneType.Explosive, ResourceType.Echolith) =>
                    Mathf.Max(0, economy.explosiveDroneEcholithCost),
                _ => 0
            };
        }

        private static float GetConfiguredProductionDuration(DroneType type)
        {
            EconomyBalance economy = GameBalanceConfig.Current.Economy;
            return Mathf.Max(
                0.1f,
                type == DroneType.Mining
                    ? economy.miningDroneProductionDuration
                    : economy.explosiveDroneProductionDuration);
        }

        private void EnsureBlueprintCache()
        {
            if (blueprintByType.Count == 0)
                BuildBlueprintCache();
        }

        private void BuildBlueprintCache()
        {
            blueprintByType.Clear();

            foreach (DroneBlueprint blueprint in blueprints)
            {
                if (blueprint?.Prefab == null)
                    continue;

                if (blueprintByType.ContainsKey(blueprint.Type))
                {
                    Debug.LogWarning(
                        $"Duplicate {blueprint.Type} blueprint in {nameof(DroneBay)}; " +
                        "the last blueprint wins.",
                        this);
                }

                blueprintByType[blueprint.Type] = blueprint;
            }
        }

        [Serializable]
        private sealed class DroneBlueprint
        {
            [SerializeField]
            private DroneType type;

            [SerializeField]
            private DroneAgent prefab;

            public DroneType Type => type;
            public DroneAgent Prefab => prefab;
        }
    }
}
