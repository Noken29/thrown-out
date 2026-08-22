using System.Collections.Generic;
using Arena.Cell;
using Arena.Visuals;
using UnityEngine;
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
        private int echolyteResourceMinVeinCount;

        [SerializeField]
        private int echolyteResourceMaxVeinCount;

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

        private void Awake()
        {
            if (tileProvider == null)
                tileProvider = GetComponent<ArenaTileProvider>();

            if (resourcePresenter == null)
                resourcePresenter = GetComponent<ResourceTilePresenter>();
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

            if (echolyteResourceMinVeinCount > echolyteResourceMaxVeinCount)
                echolyteResourceMinVeinCount = echolyteResourceMaxVeinCount;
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
            int echolyteVeinCount = Random.Range(
                echolyteResourceMinVeinCount,
                echolyteResourceMaxVeinCount + 1);

            GenerateMetalVeins(
                metalVeinCount,
                normalizedRadius,
                occupied);

            GenerateScatteredResourceCells(
                echolyteVeinCount,
                normalizedRadius,
                ResourceType.Echolith,
                5,
                20,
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

        private void GenerateScatteredResourceCells(
            int count,
            int normalizedRadius,
            ResourceType resourceType,
            int minAmount,
            int maxAmount,
            HashSet<Vector3Int> occupied)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3Int position = GetRandomPositionInsideCircle(normalizedRadius);

                if (!occupied.Add(position))
                {
                    i--;
                    continue;
                }

                AddResourceCell(
                    position,
                    resourceType,
                    Random.Range(minAmount, maxAmount + 1),
                    maxAmount);
            }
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
