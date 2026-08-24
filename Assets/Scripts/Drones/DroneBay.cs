using System;
using System.Collections.Generic;
using Arena;
using Arena.Cell;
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

        [Header("Module capacity")]
        [SerializeField, Min(1)]
        private int maximumActiveDrones = 10;

        [Header("Mining orders")]
        [SerializeField]
        private ResourceType selectedMiningResource = ResourceType.Metal;

        [Header("Blueprints")]
        [SerializeField]
        private List<DroneBlueprint> blueprints = new();

        private readonly HashSet<DroneAgent> activeDrones = new();
        private readonly Queue<DroneBlueprint> pendingOrders = new();
        private readonly Dictionary<DroneType, DroneBlueprint> blueprintByType = new();

        private DroneBlueprint currentProduction;
        private float productionElapsed;

        public int ActiveDroneCount => activeDrones.Count;
        public int MaximumActiveDrones => maximumActiveDrones;
        public int PendingOrderCount =>
            pendingOrders.Count + (currentProduction != null ? 1 : 0);
        public int ReservedDroneCount => ActiveDroneCount + PendingOrderCount;
        public bool IsProducing => currentProduction != null;
        public DroneType? CurrentProductionType => currentProduction?.Type;
        public float ProductionProgress01 => currentProduction == null
            ? 0f
            : Mathf.Clamp01(
                productionElapsed / currentProduction.ProductionDuration);
        public ResourceType SelectedMiningResource => selectedMiningResource;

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

            if (productionElapsed >= currentProduction.ProductionDuration)
                CompleteCurrentProduction();
        }

        public bool TryOrder(DroneType type)
        {
            if (!enabled || ReservedDroneCount >= maximumActiveDrones ||
                !blueprintByType.TryGetValue(type, out DroneBlueprint blueprint))
            {
                return false;
            }

            if (!homeStorage.TryRemove(ResourceType.Metal, blueprint.MetalCost))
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

        public int GetMetalCost(DroneType type)
        {
            EnsureBlueprintCache();
            return blueprintByType.TryGetValue(type, out DroneBlueprint blueprint)
                ? blueprint.MetalCost
                : 0;
        }

        public float GetProductionDuration(DroneType type)
        {
            EnsureBlueprintCache();
            return blueprintByType.TryGetValue(type, out DroneBlueprint blueprint)
                ? blueprint.ProductionDuration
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
            {
                homeStorage.AddUpTo(
                    ResourceType.Metal,
                    completedBlueprint.MetalCost);
            }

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
                maximumActiveDrones);
            StateChanged?.Invoke();
            return true;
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
                maximumActiveDrones);
            StateChanged?.Invoke();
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

            [SerializeField, Min(1)]
            private int metalCost;

            [SerializeField, Min(0.1f)]
            private float productionDuration = 2f;

            public DroneType Type => type;
            public DroneAgent Prefab => prefab;
            public int MetalCost => Mathf.Max(1, metalCost);
            public float ProductionDuration =>
                Mathf.Max(0.1f, productionDuration);
        }
    }
}
