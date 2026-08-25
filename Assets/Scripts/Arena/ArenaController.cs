using System;
using System.Collections.Generic;
using Arena.Cell;
using Arena.Generation;
using Arena.Visuals;
using Balance;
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
        private readonly Dictionary<int, HashSet<UnityEngine.Object>>
            veinReservations = new();
        private readonly Dictionary<Vector3Int, UnityEngine.Object>
            resourceCellReservations = new();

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
            resourceCellReservations.Clear();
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

                if (!IsCellAvailable(candidate.Position, owner) ||
                    !HasAvailableVeinSlot(candidate.VeinId, owner))
                    continue;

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

            ReserveVeinSlot(resourceCell.VeinId, owner);
            ReserveResourceCell(resourceCell.Position, owner);
            return true;
        }

        public bool TryFindClosestResourceInVein(
            int veinId,
            Vector3 worldPosition,
            UnityEngine.Object owner,
            out ResourceCell resourceCell)
        {
            if (owner == null)
                throw new ArgumentNullException(nameof(owner));

            float closestDistanceSquared = float.MaxValue;
            resourceCell = null;

            foreach (ResourceCell candidate in resourceMap.Values)
            {
                if (candidate.IsDepleted || candidate.VeinId != veinId ||
                    !IsCellAvailable(candidate.Position, owner))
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

            if (resourceCell == null)
                return false;

            ReserveResourceCell(resourceCell.Position, owner);
            return true;
        }

        public void ReleaseVeinReservation(
            int veinId,
            UnityEngine.Object owner)
        {
            if (owner == null)
                return;

            if (veinReservations.TryGetValue(
                    veinId,
                    out HashSet<UnityEngine.Object> owners))
            {
                owners.Remove(owner);

                if (owners.Count == 0)
                    veinReservations.Remove(veinId);
            }

            ReleaseResourceCells(owner);
        }

        private bool HasAvailableVeinSlot(
            int veinId,
            UnityEngine.Object owner)
        {
            if (!veinReservations.TryGetValue(
                    veinId,
                    out HashSet<UnityEngine.Object> owners))
            {
                return true;
            }

            owners.RemoveWhere(candidate => candidate == null);

            if (owners.Count == 0)
            {
                veinReservations.Remove(veinId);
                return true;
            }

            return owners.Contains(owner) ||
                   owners.Count < GetVeinDroneCapacity(veinId);
        }

        private int GetVeinDroneCapacity(int veinId)
        {
            int activeCellCount = 0;
            int remainingResourceAmount = 0;

            foreach (ResourceCell cell in resourceMap.Values)
            {
                if (cell.IsDepleted || cell.VeinId != veinId)
                    continue;

                activeCellCount++;
                remainingResourceAmount += cell.RemainingAmount;
            }

            MiningBalance mining = GameBalanceConfig.Current.Mining;
            int capacityByAmount = Mathf.CeilToInt(
                remainingResourceAmount /
                (float)Mathf.Max(1, mining.resourceAmountPerDroneSlot));

            // Every drone still reserves a separate resource cell. This allows
            // several drones to work one rich echolith vein without stacking
            // multiple drones on exactly the same tile.
            int capacity = Mathf.Min(activeCellCount, capacityByAmount);
            return Mathf.Clamp(
                capacity,
                1,
                Mathf.Max(1, mining.maximumDronesPerVein));
        }

        private bool IsCellAvailable(
            Vector3Int position,
            UnityEngine.Object owner)
        {
            if (!resourceCellReservations.TryGetValue(
                    position,
                    out UnityEngine.Object existingOwner))
            {
                return true;
            }

            if (existingOwner == null)
            {
                resourceCellReservations.Remove(position);
                return true;
            }

            return existingOwner == owner;
        }

        private void ReserveVeinSlot(
            int veinId,
            UnityEngine.Object owner)
        {
            if (!veinReservations.TryGetValue(
                    veinId,
                    out HashSet<UnityEngine.Object> owners))
            {
                owners = new HashSet<UnityEngine.Object>();
                veinReservations.Add(veinId, owners);
            }

            owners.Add(owner);
        }

        private void ReserveResourceCell(
            Vector3Int position,
            UnityEngine.Object owner)
        {
            ReleaseResourceCells(owner);
            resourceCellReservations[position] = owner;
        }

        private void ReleaseResourceCells(UnityEngine.Object owner)
        {
            var positionsToRelease = new List<Vector3Int>();

            foreach (KeyValuePair<Vector3Int, UnityEngine.Object> reservation in
                     resourceCellReservations)
            {
                if (reservation.Value == null || reservation.Value == owner)
                    positionsToRelease.Add(reservation.Key);
            }

            foreach (Vector3Int position in positionsToRelease)
                resourceCellReservations.Remove(position);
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

        public Vector3 GetRandomEdgeWorldPosition(
            Vector2 direction,
            float halfArcDegrees)
        {
            if (edgeCells.Count == 0)
            {
                Debug.LogError("Arena has no generated edge cells.", this);
                return transform.position;
            }

            if (direction.sqrMagnitude <= Mathf.Epsilon)
                return GetRandomEdgeWorldPosition();

            direction.Normalize();
            float clampedHalfArc = Mathf.Clamp(halfArcDegrees, 0f, 180f);
            float minimumDot = Mathf.Cos(clampedHalfArc * Mathf.Deg2Rad);
            Vector3Int selectedCell = default;
            int matchingCellCount = 0;

            // Reservoir sampling avoids creating a temporary list every wave.
            foreach (Vector3Int edgeCell in edgeCells)
            {
                Vector2 edgeDirection = new Vector2(edgeCell.x, edgeCell.y);

                if (edgeDirection.sqrMagnitude <= Mathf.Epsilon ||
                    Vector2.Dot(edgeDirection.normalized, direction) < minimumDot)
                {
                    continue;
                }

                matchingCellCount++;

                if (UnityEngine.Random.Range(0, matchingCellCount) == 0)
                    selectedCell = edgeCell;
            }

            return matchingCellCount > 0
                ? terrain.GetCellCenterWorld(selectedCell)
                : GetRandomEdgeWorldPosition();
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
            resourceCellReservations.Remove(resourceCell.Position);

            foreach (ResourceCell remainingCell in resourceMap.Values)
            {
                if (remainingCell.VeinId == resourceCell.VeinId)
                    return;
            }

            veinReservations.Remove(resourceCell.VeinId);
        }
    }
}
