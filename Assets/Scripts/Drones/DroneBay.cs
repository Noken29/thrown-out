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
        [Header("Dependencies")]
        [SerializeField]
        private ArenaController arena;

        [SerializeField]
        private ResourceStorage homeStorage;

        [SerializeField]
        private Transform launchPoint;

        [SerializeField]
        private Transform droneContainer;

        [Header("Capacity")]
        [SerializeField, Min(1)]
        private int maximumActiveDrones = 10;

        [Header("Blueprints")]
        [SerializeField]
        private List<DroneBlueprint> blueprints = new();

        private readonly HashSet<DroneAgent> activeDrones = new();
        private readonly Dictionary<DroneType, DroneBlueprint> blueprintByType = new();

        public int ActiveDroneCount => activeDrones.Count;
        public int MaximumActiveDrones => maximumActiveDrones;

        public event Action<int, int> ActiveCountChanged;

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

        public bool TryDeploy(DroneType type)
        {
            if (!enabled || activeDrones.Count >= maximumActiveDrones ||
                !blueprintByType.TryGetValue(type, out DroneBlueprint blueprint))
            {
                return false;
            }

            int metalCost = blueprint.MetalCost;
            if (!homeStorage.TryRemove(ResourceType.Metal, metalCost))
                return false;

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
                    arena));
            }
            catch (Exception exception)
            {
                if (drone != null)
                {
                    drone.Released -= OnDroneReleased;
                    activeDrones.Remove(drone);
                    Destroy(drone.gameObject);
                }

                homeStorage.AddUpTo(ResourceType.Metal, metalCost);
                Debug.LogException(exception, this);
                return false;
            }

            ActiveCountChanged?.Invoke(
                activeDrones.Count,
                maximumActiveDrones);
            return true;
        }

        public int GetMetalCost(DroneType type)
        {
            if (blueprintByType.Count == 0)
                BuildBlueprintCache();

            return blueprintByType.TryGetValue(type, out DroneBlueprint blueprint)
                ? blueprint.MetalCost
                : 0;
        }

        private void OnDestroy()
        {
            foreach (DroneAgent drone in activeDrones)
            {
                if (drone != null)
                    drone.Released -= OnDroneReleased;
            }

            activeDrones.Clear();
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

            public DroneType Type => type;
            public DroneAgent Prefab => prefab;
            public int MetalCost => Mathf.Max(1, metalCost);
        }
    }
}
