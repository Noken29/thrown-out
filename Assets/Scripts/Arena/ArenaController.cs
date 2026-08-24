using System;
using System.Collections.Generic;
using Arena.Cell;
using Arena.Generation;
using Arena.Visuals;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Tilemaps;

namespace Arena
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ArenaTileProvider))]
    [RequireComponent(typeof(ResourceTilePresenter))]
    public sealed class ArenaController : MonoBehaviour
    {
        [Header("Map")]
        [SerializeField, Min(11)]
        private int radius = 25;

        [Header("Metal veins")]
        [SerializeField, Min(0)]
        private int metalResourceMinVeinCount;

        [SerializeField, Min(0)]
        private int metalResourceMaxVeinCount;

        [SerializeField, Min(1)]
        private int metalMinVeinRadius = 2;

        [SerializeField, Min(1)]
        private int metalMaxVeinRadius = 4;

        [SerializeField, Min(4)]
        private int metalMaxAmountPerCell = 100;

        [Header("Echolith veins")]
        [FormerlySerializedAs("echolyteResourceMinVeinCount")]
        [SerializeField, Min(0)]
        private int echolithResourceMinVeinCount;

        [FormerlySerializedAs("echolyteResourceMaxVeinCount")]
        [SerializeField, Min(0)]
        private int echolithResourceMaxVeinCount;

        [SerializeField, Min(1)]
        private int echolithMinTilesPerVein = 1;

        [SerializeField, Min(1)]
        private int echolithMaxTilesPerVein = 3;

        [SerializeField, Min(1)]
        private int echolithMinAmountPerCell = 5;

        [SerializeField, Min(1)]
        private int echolithMaxAmountPerCell = 20;

        [Header("Scene dependencies")]
        [SerializeField]
        private Tilemap terrain;

        [SerializeField]
        private Tilemap resources;

        [SerializeField]
        private ArenaTileProvider tileProvider;

        [SerializeField]
        private ResourceTilePresenter resourcePresenter;

        private readonly CellMap<ResourceCell> resourceMap = new();
        private readonly List<Vector3Int> edgeCells = new();
        private readonly Dictionary<int, UnityEngine.Object> veinReservations = new();

        private void Awake()
        {
            if (tileProvider == null)
                tileProvider = GetComponent<ArenaTileProvider>();

            if (resourcePresenter == null)
                resourcePresenter = GetComponent<ResourceTilePresenter>();

            if (terrain == null || resources == null)
            {
                Debug.LogError(
                    $"{nameof(ArenaController)} needs terrain and resource tilemaps.",
                    this);
                enabled = false;
                return;
            }

            resourcePresenter.Configure(resources, tileProvider);
        }

        private void Start()
        {
            if (enabled)
                Generate();
        }

        private void OnDestroy()
        {
            foreach (ResourceCell cell in resourceMap.Values)
                cell.Depleted -= OnResourceDepleted;

            veinReservations.Clear();
        }

        private void OnValidate()
        {
            radius = Mathf.Max(11, radius);

            if (radius % 2 == 0)
                radius++;

            metalResourceMinVeinCount =
                Mathf.Max(0, metalResourceMinVeinCount);
            metalResourceMaxVeinCount = Mathf.Max(
                metalResourceMinVeinCount,
                metalResourceMaxVeinCount);
            metalMinVeinRadius = Mathf.Max(1, metalMinVeinRadius);
            metalMaxVeinRadius = Mathf.Max(
                metalMinVeinRadius,
                metalMaxVeinRadius);
            metalMaxAmountPerCell = Mathf.Max(4, metalMaxAmountPerCell);

            echolithResourceMinVeinCount =
                Mathf.Max(0, echolithResourceMinVeinCount);
            echolithResourceMaxVeinCount = Mathf.Max(
                echolithResourceMinVeinCount,
                echolithResourceMaxVeinCount);
            echolithMinTilesPerVein =
                Mathf.Max(1, echolithMinTilesPerVein);
            echolithMaxTilesPerVein = Mathf.Max(
                echolithMinTilesPerVein,
                echolithMaxTilesPerVein);
            echolithMinAmountPerCell =
                Mathf.Max(1, echolithMinAmountPerCell);
            echolithMaxAmountPerCell = Mathf.Max(
                echolithMinAmountPerCell,
                echolithMaxAmountPerCell);
        }

        public bool TryGetResourceAtWorld(
            Vector3 worldPosition,
            out ResourceCell resourceCell)
        {
            Vector3Int cellPosition = resources.WorldToCell(worldPosition);
            resourceCell = resourceMap.TryGet(cellPosition);
            return resourceCell != null;
        }

        public bool TryFindClosestResource(
            Vector3 worldPosition,
            int searchRadius,
            out ResourceCell resourceCell)
        {
            return TryFindClosestResource(
                worldPosition,
                searchRadius,
                null,
                out resourceCell);
        }

        public bool TryFindClosestResource(
            Vector3 worldPosition,
            int searchRadius,
            Predicate<ResourceCell> predicate,
            out ResourceCell resourceCell)
        {
            Vector3Int center = resources.WorldToCell(worldPosition);
            int radiusSquared = searchRadius * searchRadius;
            int closestDistanceSquared = int.MaxValue;
            resourceCell = null;

            for (int shiftX = -searchRadius; shiftX <= searchRadius; shiftX++)
            {
                for (int shiftY = -searchRadius; shiftY <= searchRadius; shiftY++)
                {
                    int distanceSquared = shiftX * shiftX + shiftY * shiftY;

                    if (distanceSquared > radiusSquared ||
                        distanceSquared >= closestDistanceSquared)
                    {
                        continue;
                    }

                    Vector3Int position =
                        center + new Vector3Int(shiftX, shiftY, 0);
                    ResourceCell candidate = resourceMap.TryGet(position);

                    if (candidate == null || candidate.IsDepleted ||
                        (predicate != null && !predicate(candidate)))
                        continue;

                    resourceCell = candidate;
                    closestDistanceSquared = distanceSquared;
                }
            }

            return resourceCell != null;
        }

        public Vector3 GetCellCenterWorld(Vector3Int position)
        {
            return terrain.GetCellCenterWorld(position);
        }

        public bool TryReserveClosestVein(
            Vector3 worldPosition,
            float maximumDistance,
            ResourceType type,
            UnityEngine.Object owner,
            out ResourceCell resourceCell)
        {
            if (owner == null)
                throw new ArgumentNullException(nameof(owner));

            float maximumDistanceSquared = maximumDistance * maximumDistance;
            float closestDistanceSquared = float.MaxValue;
            resourceCell = null;

            foreach (ResourceCell candidate in resourceMap.Values)
            {
                if (candidate.IsDepleted || candidate.Type != type)
                    continue;

                if (veinReservations.TryGetValue(
                        candidate.VeinId,
                        out UnityEngine.Object existingOwner))
                {
                    if (existingOwner != null && existingOwner != owner)
                        continue;

                    if (existingOwner == null)
                        veinReservations.Remove(candidate.VeinId);
                }

                Vector3 candidatePosition =
                    resources.GetCellCenterWorld(candidate.Position);
                float distanceSquared =
                    (candidatePosition - worldPosition).sqrMagnitude;

                if (distanceSquared > maximumDistanceSquared ||
                    distanceSquared >= closestDistanceSquared)
                {
                    continue;
                }

                closestDistanceSquared = distanceSquared;
                resourceCell = candidate;
            }

            if (resourceCell == null)
                return false;

            veinReservations[resourceCell.VeinId] = owner;
            return true;
        }

        public bool TryFindClosestResourceInVein(
            int veinId,
            Vector3 worldPosition,
            out ResourceCell resourceCell)
        {
            float closestDistanceSquared = float.MaxValue;
            resourceCell = null;

            foreach (ResourceCell candidate in resourceMap.Values)
            {
                if (candidate.IsDepleted || candidate.VeinId != veinId)
                    continue;

                Vector3 candidatePosition =
                    resources.GetCellCenterWorld(candidate.Position);
                float distanceSquared =
                    (candidatePosition - worldPosition).sqrMagnitude;

                if (distanceSquared >= closestDistanceSquared)
                    continue;

                closestDistanceSquared = distanceSquared;
                resourceCell = candidate;
            }

            return resourceCell != null;
        }

        public void ReleaseVeinReservation(
            int veinId,
            UnityEngine.Object owner)
        {
            if (!veinReservations.TryGetValue(
                    veinId,
                    out UnityEngine.Object existingOwner) ||
                existingOwner != owner)
            {
                return;
            }

            veinReservations.Remove(veinId);
        }

        public Vector3 GetRandomEdgeWorldPosition()
        {
            if (edgeCells.Count == 0)
            {
                Debug.LogError("Arena has no generated edge cells.", this);
                return transform.position;
            }

            int index = UnityEngine.Random.Range(0, edgeCells.Count);
            return terrain.GetCellCenterWorld(edgeCells[index]);
        }

        private void Generate()
        {
            var generator = new ArenaGenerator(CreateGenerationSettings());
            ArenaGenerationResult result = generator.Generate();

            edgeCells.Clear();
            edgeCells.AddRange(result.EdgeCells);

            foreach (Vector3Int position in result.TerrainCells)
                terrain.SetTile(position, tileProvider.GetRandomTerrainTile());

            foreach (ResourceSpawnData spawn in result.Resources)
                AddResourceCell(spawn);
        }

        private ArenaGenerationSettings CreateGenerationSettings()
        {
            return new ArenaGenerationSettings(
                radius,
                new MetalVeinSettings(
                    metalResourceMinVeinCount,
                    metalResourceMaxVeinCount,
                    metalMinVeinRadius,
                    metalMaxVeinRadius,
                    metalMaxAmountPerCell),
                new EcholithVeinSettings(
                    echolithResourceMinVeinCount,
                    echolithResourceMaxVeinCount,
                    echolithMinTilesPerVein,
                    echolithMaxTilesPerVein,
                    echolithMinAmountPerCell,
                    echolithMaxAmountPerCell));
        }

        private void AddResourceCell(ResourceSpawnData spawn)
        {
            var resourceCell = new ResourceCell(
                spawn.Position,
                spawn.Type,
                spawn.InitialAmount,
                spawn.Capacity,
                spawn.VeinId);

            resourceCell.Depleted += OnResourceDepleted;
            resourceMap.Add(resourceCell);
            resourcePresenter.Present(resourceCell);
        }

        private void OnResourceDepleted(ResourceCell resourceCell)
        {
            resourceCell.Depleted -= OnResourceDepleted;
            resourceMap.Remove(resourceCell);
            resourcePresenter.Remove(resourceCell);

            foreach (ResourceCell remainingCell in resourceMap.Values)
            {
                if (remainingCell.VeinId == resourceCell.VeinId)
                    return;
            }

            veinReservations.Remove(resourceCell.VeinId);
        }
    }
}
