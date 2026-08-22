using System.Collections.Generic;
using Arena.Cell;
using Arena.Visuals;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Arena
{
    [RequireComponent(typeof(ArenaTileProvider))]
    public sealed class ArenaController : MonoBehaviour
    {
        [SerializeField, Min(11)]
        private int radius;

        [SerializeField]
        private int metalResourceMinVeinCount;

        [SerializeField]
        private int metalResourceMaxVeinCount;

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

        private CellMap<ResourceCell> ResourceMap { get; } = new();
        private readonly List<Vector3Int> edgeCells = new();

        private void Awake()
        {
            if (tileProvider == null)
                tileProvider = GetComponent<ArenaTileProvider>();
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

            GenerateResourceCells(
                metalVeinCount,
                normalizedRadius,
                ResourceType.Metal,
                30,
                100,
                occupied);

            GenerateResourceCells(
                echolyteVeinCount,
                normalizedRadius,
                ResourceType.Echolith,
                5,
                20,
                occupied);
        }

        private void GenerateResourceCells(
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

                var resourceCell = new ResourceCell(
                    position,
                    resourceType,
                    Random.Range(minAmount, maxAmount + 1));

                resourceCell.Depleted += OnResourceDepleted;
                ResourceMap.Add(resourceCell);
                resources.SetTile(
                    position,
                    tileProvider.GetRandomResourceTile(resourceType));
            }
        }

        private static Vector3Int GetRandomPositionInsideCircle(int normalizedRadius)
        {
            int x;
            int y;

            do
            {
                x = Random.Range(-normalizedRadius, normalizedRadius);
                y = Random.Range(-normalizedRadius, normalizedRadius);
            } while (x * x + y * y > normalizedRadius * normalizedRadius);

            return new Vector3Int(x, y, 0);
        }

        private void OnResourceDepleted(ResourceCell resourceCell)
        {
            resourceCell.Depleted -= OnResourceDepleted;
            ResourceMap.Remove(resourceCell);
            resources.SetTile(resourceCell.Position, null);
        }

    }
}
