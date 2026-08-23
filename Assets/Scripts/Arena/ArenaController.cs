using System.Collections.Generic;
using Arena.Cell;
using Arena.Visuals;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Tilemaps;

namespace Arena
{
    [RequireComponent(typeof(ArenaTileProvider))]
    [RequireComponent(typeof(ResourceTilePresenter))]
    public sealed class ArenaController : MonoBehaviour
    {
        [SerializeField, Min(11)]
        private int radius;

        [SerializeField]
        private int metalResourceMinVeinCount;

        [SerializeField]
        private int metalResourceMaxVeinCount;

        [Header("Metal vein shape")]
        [SerializeField, Min(1)]
        private int metalMinVeinRadius = 2;

        [SerializeField, Min(1)]
        private int metalMaxVeinRadius = 4;

        [SerializeField, Min(4)]
        private int metalMaxAmountPerCell = 100;

        [SerializeField]
        [FormerlySerializedAs("echolyteResourceMinVeinCount")]
        private int echolithResourceMinVeinCount;

        [SerializeField]
        [FormerlySerializedAs("echolyteResourceMaxVeinCount")]
        private int echolithResourceMaxVeinCount;

        [Header("Echolith vein shape")]
        [SerializeField, Min(1)]
        private int echolithMinTilesPerVein = 1;

        [SerializeField, Min(1)]
        private int echolithMaxTilesPerVein = 3;

        [SerializeField, Min(1)]
        private int echolithMinAmountPerCell = 5;

        [SerializeField, Min(1)]
        private int echolithMaxAmountPerCell = 20;

        [SerializeField]
        private Tilemap terrain;

        [SerializeField]
        private Tilemap resources;

        [SerializeField]
        private ArenaTileProvider tileProvider;

        [SerializeField]
        private ResourceTilePresenter resourcePresenter;

        private CellMap<ResourceCell> ResourceMap { get; } = new();
        private readonly List<Vector3Int> edgeCells = new();

        private static readonly Vector3Int[] CardinalDirections =
        {
            Vector3Int.up,
            Vector3Int.right,
            Vector3Int.down,
            Vector3Int.left
        };

        private void Awake()
        {
            if (tileProvider == null)
                tileProvider = GetComponent<ArenaTileProvider>();

            if (resourcePresenter == null)
                resourcePresenter = GetComponent<ResourceTilePresenter>();

            resourcePresenter.Configure(resources, tileProvider);
        }

        private void Start()
        {
            GenerateArena();
            GenerateResources();
        }

        private void OnValidate()
        {
            if (radius % 2 == 0)
                radius++;

            if (metalResourceMinVeinCount > metalResourceMaxVeinCount)
                metalResourceMinVeinCount = metalResourceMaxVeinCount;

            metalMinVeinRadius = Mathf.Max(1, metalMinVeinRadius);
            metalMaxVeinRadius = Mathf.Max(metalMinVeinRadius, metalMaxVeinRadius);
            metalMaxAmountPerCell = Mathf.Max(4, metalMaxAmountPerCell);

            if (echolithResourceMinVeinCount > echolithResourceMaxVeinCount)
                echolithResourceMinVeinCount = echolithResourceMaxVeinCount;

            echolithMinTilesPerVein = Mathf.Max(1, echolithMinTilesPerVein);
            echolithMaxTilesPerVein = Mathf.Max(
                echolithMinTilesPerVein,
                echolithMaxTilesPerVein);
            echolithMinAmountPerCell = Mathf.Max(1, echolithMinAmountPerCell);
            echolithMaxAmountPerCell = Mathf.Max(
                echolithMinAmountPerCell,
                echolithMaxAmountPerCell);
        }

        public bool TryGetResourceAtWorld(
            Vector3 worldPosition,
            out ResourceCell resourceCell)
        {
            Vector3Int cellPosition = resources.WorldToCell(worldPosition);
            resourceCell = ResourceMap.TryGet(cellPosition);
            return resourceCell != null;
        }

        public bool TryFindClosestResource(
            Vector3 worldPosition,
            int searchRadius,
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

                    Vector3Int position = center + new Vector3Int(shiftX, shiftY, 0);
                    ResourceCell candidate = ResourceMap.TryGet(position);

                    if (candidate == null || candidate.IsDepleted)
                        continue;

                    resourceCell = candidate;
                    closestDistanceSquared = distanceSquared;
                }
            }

            return resourceCell != null;
        }

        private void GenerateArena()
        {
            int innerRadius = radius - 1;

            edgeCells.Clear();

            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    int distanceSquared = x * x + y * y;

                    if (distanceSquared > radius * radius)
                        continue;

                    var position = new Vector3Int(x, y, 0);
                    terrain.SetTile(position, tileProvider.GetRandomTerrainTile());

                    if (distanceSquared >= innerRadius * innerRadius)
                        edgeCells.Add(position);
                }
            }
        }
        
        public Vector3 GetRandomEdgeWorldPosition()
        {
            int index = Random.Range(0, edgeCells.Count);
            return terrain.GetCellCenterWorld(edgeCells[index]);
        }

        private void GenerateResources()
        {
            int normalizedRadius = radius - 2;
            var occupied = new HashSet<Vector3Int>();

            int metalVeinCount = Random.Range(
                metalResourceMinVeinCount,
                metalResourceMaxVeinCount + 1);
            int echolithVeinCount = Random.Range(
                echolithResourceMinVeinCount,
                echolithResourceMaxVeinCount + 1);

            // Generate the rare resource first so common metal veins cannot
            // consume all suitable positions and starve echolith generation.
            GenerateEcholithVeins(
                echolithVeinCount,
                normalizedRadius,
                occupied);

            GenerateMetalVeins(
                metalVeinCount,
                normalizedRadius,
                occupied);
        }

        private void GenerateMetalVeins(
            int veinCount,
            int normalizedRadius,
            HashSet<Vector3Int> occupied)
        {
            for (int veinIndex = 0; veinIndex < veinCount; veinIndex++)
            {
                int veinRadius = Random.Range(
                    metalMinVeinRadius,
                    metalMaxVeinRadius + 1);

                if (!TryFindVeinCenter(
                        normalizedRadius,
                        veinRadius,
                        occupied,
                        out Vector3Int center))
                {
                    continue;
                }

                GenerateMetalVein(
                    center,
                    veinRadius,
                    normalizedRadius,
                    occupied);
            }
        }

        private void GenerateMetalVein(
            Vector3Int center,
            int veinRadius,
            int normalizedRadius,
            HashSet<Vector3Int> occupied)
        {
            float irregularEdgeStart = veinRadius * 0.65f;

            for (int shiftX = -veinRadius; shiftX <= veinRadius; shiftX++)
            {
                for (int shiftY = -veinRadius; shiftY <= veinRadius; shiftY++)
                {
                    float distance = Mathf.Sqrt(shiftX * shiftX + shiftY * shiftY);

                    if (distance > veinRadius)
                        continue;

                    if (distance > irregularEdgeStart)
                    {
                        float edgeProgress = Mathf.InverseLerp(
                            irregularEdgeStart,
                            veinRadius,
                            distance);

                        if (Random.value < edgeProgress * 0.35f)
                            continue;
                    }

                    Vector3Int position = center + new Vector3Int(shiftX, shiftY, 0);

                    if (position.x * position.x + position.y * position.y >
                        normalizedRadius * normalizedRadius)
                    {
                        continue;
                    }

                    if (!occupied.Add(position))
                        continue;

                    ResourceRichness richness = GetRichness(distance, veinRadius);
                    int initialAmount = GetMetalAmount(richness);
                    AddResourceCell(
                        position,
                        ResourceType.Metal,
                        initialAmount,
                        metalMaxAmountPerCell);
                }
            }
        }

        private bool TryFindVeinCenter(
            int normalizedRadius,
            int veinRadius,
            HashSet<Vector3Int> occupied,
            out Vector3Int center)
        {
            int centerRadius = Mathf.Max(0, normalizedRadius - veinRadius);
            int separationRadius = veinRadius + 1;

            for (int attempt = 0; attempt < 100; attempt++)
            {
                Vector3Int candidate = GetRandomPositionInsideCircle(centerRadius);

                if (HasOccupiedCellNearby(candidate, separationRadius, occupied))
                    continue;

                center = candidate;
                return true;
            }

            center = default;
            return false;
        }

        private static bool HasOccupiedCellNearby(
            Vector3Int center,
            int searchRadius,
            HashSet<Vector3Int> occupied)
        {
            int searchRadiusSquared = searchRadius * searchRadius;

            for (int shiftX = -searchRadius; shiftX <= searchRadius; shiftX++)
            {
                for (int shiftY = -searchRadius; shiftY <= searchRadius; shiftY++)
                {
                    if (shiftX * shiftX + shiftY * shiftY > searchRadiusSquared)
                        continue;

                    if (occupied.Contains(center + new Vector3Int(shiftX, shiftY, 0)))
                        return true;
                }
            }

            return false;
        }

        private static ResourceRichness GetRichness(float distance, int veinRadius)
        {
            float distanceRatio = distance / Mathf.Max(1f, veinRadius);

            if (distanceRatio <= 0.35f)
                return ResourceRichness.Rich;

            if (distanceRatio <= 0.55f)
                return ResourceRichness.Normal;

            if (distanceRatio <= 0.8f)
                return ResourceRichness.Poor;

            return ResourceRichness.VeryPoor;
        }

        private int GetMetalAmount(ResourceRichness richness)
        {
            int level = (int)richness;
            int minAmount = Mathf.FloorToInt(metalMaxAmountPerCell * level / 4f) + 1;
            int maxAmount = level == (int)ResourceRichness.Rich
                ? metalMaxAmountPerCell
                : Mathf.FloorToInt(metalMaxAmountPerCell * (level + 1) / 4f);

            return Random.Range(minAmount, maxAmount + 1);
        }

        private void GenerateEcholithVeins(
            int veinCount,
            int normalizedRadius,
            HashSet<Vector3Int> occupied)
        {
            for (int veinIndex = 0; veinIndex < veinCount; veinIndex++)
            {
                int targetTileCount = Random.Range(
                    echolithMinTilesPerVein,
                    echolithMaxTilesPerVein + 1);

                if (!TryFindEcholithVeinStart(
                        normalizedRadius,
                        occupied,
                        out Vector3Int start))
                {
                    continue;
                }

                var veinCells = new List<Vector3Int>(targetTileCount) { start };
                var localCells = new HashSet<Vector3Int> { start };

                while (veinCells.Count < targetTileCount &&
                       TryGrowConnectedVein(
                           veinCells,
                           localCells,
                           normalizedRadius,
                           occupied,
                           out Vector3Int next))
                {
                    veinCells.Add(next);
                    localCells.Add(next);
                }

                foreach (Vector3Int position in veinCells)
                {
                    occupied.Add(position);
                    int initialAmount = Random.Range(
                        echolithMinAmountPerCell,
                        echolithMaxAmountPerCell + 1);

                    AddResourceCell(
                        position,
                        ResourceType.Echolith,
                        initialAmount,
                        initialAmount);
                }
            }
        }

        private static bool TryGrowConnectedVein(
            IReadOnlyList<Vector3Int> veinCells,
            HashSet<Vector3Int> localCells,
            int normalizedRadius,
            HashSet<Vector3Int> occupied,
            out Vector3Int next)
        {
            int radiusSquared = normalizedRadius * normalizedRadius;
            var candidates = new HashSet<Vector3Int>();

            foreach (Vector3Int origin in veinCells)
            {
                foreach (Vector3Int direction in CardinalDirections)
                {
                    Vector3Int candidate = origin + direction;

                    if (candidate.x * candidate.x + candidate.y * candidate.y >
                        radiusSquared)
                    {
                        continue;
                    }

                    if (localCells.Contains(candidate) ||
                        HasOccupiedCellNearby(candidate, 1, occupied))
                    {
                        continue;
                    }

                    candidates.Add(candidate);
                }
            }

            if (candidates.Count == 0)
            {
                next = default;
                return false;
            }

            int selectedIndex = Random.Range(0, candidates.Count);

            foreach (Vector3Int candidate in candidates)
            {
                if (selectedIndex-- != 0)
                    continue;

                next = candidate;
                return true;
            }

            next = default;
            return false;
        }

        private static bool TryFindEcholithVeinStart(
            int normalizedRadius,
            HashSet<Vector3Int> occupied,
            out Vector3Int start)
        {
            int centerRadius = Mathf.Max(0, normalizedRadius - 1);

            for (int attempt = 0; attempt < 100; attempt++)
            {
                Vector3Int candidate = GetRandomPositionInsideCircle(centerRadius);

                if (HasOccupiedCellNearby(candidate, 1, occupied))
                    continue;

                start = candidate;
                return true;
            }

            start = default;
            return false;
        }

        private void AddResourceCell(
            Vector3Int position,
            ResourceType resourceType,
            int initialAmount,
            int capacity)
        {
            var resourceCell = new ResourceCell(
                position,
                resourceType,
                initialAmount,
                capacity);

            resourceCell.Depleted += OnResourceDepleted;
            ResourceMap.Add(resourceCell);
            resourcePresenter.Present(resourceCell);
        }

        private static Vector3Int GetRandomPositionInsideCircle(int normalizedRadius)
        {
            int x;
            int y;

            do
            {
                x = Random.Range(-normalizedRadius, normalizedRadius + 1);
                y = Random.Range(-normalizedRadius, normalizedRadius + 1);
            } while (x * x + y * y > normalizedRadius * normalizedRadius);

            return new Vector3Int(x, y, 0);
        }

        private void OnResourceDepleted(ResourceCell resourceCell)
        {
            resourceCell.Depleted -= OnResourceDepleted;
            ResourceMap.Remove(resourceCell);
            resourcePresenter.Remove(resourceCell);
        }

    }
}
