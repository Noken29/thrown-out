using System.Collections.Generic;
using Arena.Cell;
using UnityEngine;

namespace Arena.Generation
{
    public sealed class ArenaGenerator
    {
        private static readonly Vector3Int[] CardinalDirections =
        {
            Vector3Int.up,
            Vector3Int.right,
            Vector3Int.down,
            Vector3Int.left
        };

        private readonly ArenaGenerationSettings settings;
        private readonly IRandomSource random;

        public ArenaGenerator(
            ArenaGenerationSettings settings,
            IRandomSource random = null)
        {
            this.settings = settings;
            this.random = random ?? new UnityRandomSource();
        }

        public ArenaGenerationResult Generate()
        {
            var result = new ArenaGenerationResult();
            GenerateTerrain(result);
            GenerateResources(result);
            return result;
        }

        private void GenerateTerrain(ArenaGenerationResult result)
        {
            int radius = settings.Radius;
            int radiusSquared = radius * radius;
            int innerRadius = radius - 1;
            int innerRadiusSquared = innerRadius * innerRadius;

            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    int distanceSquared = x * x + y * y;

                    if (distanceSquared > radiusSquared)
                        continue;

                    var position = new Vector3Int(x, y, 0);
                    result.TerrainCells.Add(position);

                    if (distanceSquared >= innerRadiusSquared)
                        result.EdgeCells.Add(position);
                }
            }
        }

        private void GenerateResources(ArenaGenerationResult result)
        {
            int normalizedRadius = settings.Radius - 2;
            int nextVeinId = 1;
            var occupied = new HashSet<Vector3Int>();

            int echolithVeinCount = random.Range(
                settings.Echolith.MinimumVeinCount,
                settings.Echolith.MaximumVeinCount + 1);
            int metalVeinCount = random.Range(
                settings.Metal.MinimumVeinCount,
                settings.Metal.MaximumVeinCount + 1);

            // Rare deposits claim their positions first, so common metal
            // cannot starve echolith generation on crowded maps.
            GenerateEcholithVeins(
                result,
                echolithVeinCount,
                normalizedRadius,
                occupied,
                ref nextVeinId);
            GenerateMetalVeins(
                result,
                metalVeinCount,
                normalizedRadius,
                occupied,
                ref nextVeinId);
        }

        private void GenerateMetalVeins(
            ArenaGenerationResult result,
            int veinCount,
            int normalizedRadius,
            HashSet<Vector3Int> occupied,
            ref int nextVeinId)
        {
            for (int veinIndex = 0; veinIndex < veinCount; veinIndex++)
            {
                int veinRadius = random.Range(
                    settings.Metal.MinimumRadius,
                    settings.Metal.MaximumRadius + 1);

                if (!TryFindVeinCenter(
                        normalizedRadius,
                        veinRadius,
                        occupied,
                        out Vector3Int center))
                {
                    continue;
                }

                GenerateMetalVein(
                    result,
                    center,
                    veinRadius,
                    normalizedRadius,
                    occupied,
                    nextVeinId++);
            }
        }

        private void GenerateMetalVein(
            ArenaGenerationResult result,
            Vector3Int center,
            int veinRadius,
            int normalizedRadius,
            HashSet<Vector3Int> occupied,
            int veinId)
        {
            float irregularEdgeStart = veinRadius * 0.65f;
            int mapRadiusSquared = normalizedRadius * normalizedRadius;

            for (int shiftX = -veinRadius; shiftX <= veinRadius; shiftX++)
            {
                for (int shiftY = -veinRadius; shiftY <= veinRadius; shiftY++)
                {
                    float distance = Mathf.Sqrt(
                        shiftX * shiftX + shiftY * shiftY);

                    if (distance > veinRadius)
                        continue;

                    if (distance > irregularEdgeStart)
                    {
                        float edgeProgress = Mathf.InverseLerp(
                            irregularEdgeStart,
                            veinRadius,
                            distance);

                        if (random.Value < edgeProgress * 0.35f)
                            continue;
                    }

                    Vector3Int position =
                        center + new Vector3Int(shiftX, shiftY, 0);

                    if (position.x * position.x + position.y * position.y >
                        mapRadiusSquared)
                    {
                        continue;
                    }

                    if (!occupied.Add(position))
                        continue;

                    ResourceRichness richness =
                        GetRichness(distance, veinRadius);
                    int initialAmount = GetMetalAmount(richness);

                    result.Resources.Add(new ResourceSpawnData(
                        position,
                        ResourceType.Metal,
                        initialAmount,
                        settings.Metal.MaximumAmountPerCell,
                        veinId));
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
                Vector3Int candidate =
                    GetRandomPositionInsideCircle(centerRadius);

                if (HasOccupiedCellNearby(
                        candidate,
                        separationRadius,
                        occupied))
                {
                    continue;
                }

                center = candidate;
                return true;
            }

            center = default;
            return false;
        }

        private void GenerateEcholithVeins(
            ArenaGenerationResult result,
            int veinCount,
            int normalizedRadius,
            HashSet<Vector3Int> occupied,
            ref int nextVeinId)
        {
            for (int veinIndex = 0; veinIndex < veinCount; veinIndex++)
            {
                int targetTileCount = random.Range(
                    settings.Echolith.MinimumTilesPerVein,
                    settings.Echolith.MaximumTilesPerVein + 1);

                if (!TryFindEcholithVeinStart(
                        normalizedRadius,
                        occupied,
                        out Vector3Int start))
                {
                    continue;
                }

                var veinCells = new List<Vector3Int>(targetTileCount)
                {
                    start
                };
                var localCells = new HashSet<Vector3Int> { start };
                int veinId = nextVeinId++;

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
                    int initialAmount = random.Range(
                        settings.Echolith.MinimumAmountPerCell,
                        settings.Echolith.MaximumAmountPerCell + 1);

                    result.Resources.Add(new ResourceSpawnData(
                        position,
                        ResourceType.Echolith,
                        initialAmount,
                        initialAmount,
                        veinId));
                }
            }
        }

        private bool TryGrowConnectedVein(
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

            int selectedIndex = random.Range(0, candidates.Count);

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

        private bool TryFindEcholithVeinStart(
            int normalizedRadius,
            HashSet<Vector3Int> occupied,
            out Vector3Int start)
        {
            int centerRadius = Mathf.Max(0, normalizedRadius - 1);

            for (int attempt = 0; attempt < 100; attempt++)
            {
                Vector3Int candidate =
                    GetRandomPositionInsideCircle(centerRadius);

                if (HasOccupiedCellNearby(candidate, 1, occupied))
                    continue;

                start = candidate;
                return true;
            }

            start = default;
            return false;
        }

        private Vector3Int GetRandomPositionInsideCircle(int radius)
        {
            int x;
            int y;

            do
            {
                x = random.Range(-radius, radius + 1);
                y = random.Range(-radius, radius + 1);
            } while (x * x + y * y > radius * radius);

            return new Vector3Int(x, y, 0);
        }

        private int GetMetalAmount(ResourceRichness richness)
        {
            int level = (int)richness;
            int capacity = settings.Metal.MaximumAmountPerCell;
            int minimum = Mathf.FloorToInt(capacity * level / 4f) + 1;
            int maximum = level == (int)ResourceRichness.Rich
                ? capacity
                : Mathf.FloorToInt(capacity * (level + 1) / 4f);

            return random.Range(minimum, maximum + 1);
        }

        private static ResourceRichness GetRichness(
            float distance,
            int veinRadius)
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

                    if (occupied.Contains(
                            center + new Vector3Int(shiftX, shiftY, 0)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }

    public sealed class ArenaGenerationResult
    {
        public List<Vector3Int> TerrainCells { get; } = new();
        public List<Vector3Int> EdgeCells { get; } = new();
        public List<ResourceSpawnData> Resources { get; } = new();
    }

    public readonly struct ResourceSpawnData
    {
        public Vector3Int Position { get; }
        public ResourceType Type { get; }
        public int InitialAmount { get; }
        public int Capacity { get; }
        public int VeinId { get; }

        public ResourceSpawnData(
            Vector3Int position,
            ResourceType type,
            int initialAmount,
            int capacity)
            : this(
                position,
                type,
                initialAmount,
                capacity,
                position.GetHashCode())
        {
        }

        public ResourceSpawnData(
            Vector3Int position,
            ResourceType type,
            int initialAmount,
            int capacity,
            int veinId)
        {
            Position = position;
            Type = type;
            InitialAmount = initialAmount;
            Capacity = capacity;
            VeinId = veinId;
        }
    }

    public readonly struct ArenaGenerationSettings
    {
        public int Radius { get; }
        public MetalVeinSettings Metal { get; }
        public EcholithVeinSettings Echolith { get; }

        public ArenaGenerationSettings(
            int radius,
            MetalVeinSettings metal,
            EcholithVeinSettings echolith)
        {
            Radius = Mathf.Max(3, radius);
            Metal = metal;
            Echolith = echolith;
        }
    }

    public readonly struct MetalVeinSettings
    {
        public int MinimumVeinCount { get; }
        public int MaximumVeinCount { get; }
        public int MinimumRadius { get; }
        public int MaximumRadius { get; }
        public int MaximumAmountPerCell { get; }

        public MetalVeinSettings(
            int minimumVeinCount,
            int maximumVeinCount,
            int minimumRadius,
            int maximumRadius,
            int maximumAmountPerCell)
        {
            MinimumVeinCount = Mathf.Max(0, minimumVeinCount);
            MaximumVeinCount = Mathf.Max(
                MinimumVeinCount,
                maximumVeinCount);
            MinimumRadius = Mathf.Max(1, minimumRadius);
            MaximumRadius = Mathf.Max(MinimumRadius, maximumRadius);
            MaximumAmountPerCell = Mathf.Max(4, maximumAmountPerCell);
        }
    }

    public readonly struct EcholithVeinSettings
    {
        public int MinimumVeinCount { get; }
        public int MaximumVeinCount { get; }
        public int MinimumTilesPerVein { get; }
        public int MaximumTilesPerVein { get; }
        public int MinimumAmountPerCell { get; }
        public int MaximumAmountPerCell { get; }

        public EcholithVeinSettings(
            int minimumVeinCount,
            int maximumVeinCount,
            int minimumTilesPerVein,
            int maximumTilesPerVein,
            int minimumAmountPerCell,
            int maximumAmountPerCell)
        {
            MinimumVeinCount = Mathf.Max(0, minimumVeinCount);
            MaximumVeinCount = Mathf.Max(
                MinimumVeinCount,
                maximumVeinCount);
            MinimumTilesPerVein = Mathf.Max(1, minimumTilesPerVein);
            MaximumTilesPerVein = Mathf.Max(
                MinimumTilesPerVein,
                maximumTilesPerVein);
            MinimumAmountPerCell = Mathf.Max(1, minimumAmountPerCell);
            MaximumAmountPerCell = Mathf.Max(
                MinimumAmountPerCell,
                maximumAmountPerCell);
        }
    }

    public interface IRandomSource
    {
        int Range(int minimumInclusive, int maximumExclusive);
        float Value { get; }
    }

    public sealed class UnityRandomSource : IRandomSource
    {
        public float Value => Random.value;

        public int Range(int minimumInclusive, int maximumExclusive)
        {
            return Random.Range(minimumInclusive, maximumExclusive);
        }
    }
}
