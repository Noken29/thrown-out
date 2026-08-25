using System;
using System.Collections.Generic;
using Arena;
using Balance;
using Core.Noise;
using UnityEngine;

namespace Enemies
{
    public enum AttackDirection
    {
        North,
        NorthEast,
        East,
        SouthEast,
        South,
        SouthWest,
        West,
        NorthWest
    }

    [DisallowMultipleComponent]
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField]
        private ArenaController arena;

        [SerializeField]
        private Transform fallbackTarget;

        [SerializeField]
        private Transform enemiesContainer;

        [SerializeField]
        private ThreatDirector threatDirector;

        [Header("Spawn table")]
        [SerializeField]
        private List<EnemySpawnEntry> enemyTypes = new();

        private readonly List<EnemySpawnEntry> eligibleEntries = new();
        private readonly List<EnemySpawnEntry> waveComposition = new();
        private readonly List<PendingEnemySpawn> pendingWave = new();

        private AttackDirection upcomingDirection;
        private AttackDirection activeDirection;
        private float initialDelayRemaining;
        private float waveProgress;
        private float waveElapsed;
        private float uiRefreshTimer;
        private int nextEnemyIndex;

        public event Action WaveStateChanged;

        public int WaveNumber { get; private set; }
        public bool IsSpawningWave { get; private set; }
        public AttackDirection UpcomingDirection => upcomingDirection;
        public AttackDirection ActiveDirection => activeDirection;
        public int ExpectedEnemyCount => CalculateEnemyCount();
        public int EnemiesRemainingInWave => IsSpawningWave
            ? pendingWave.Count - nextEnemyIndex
            : 0;

        public float TimeUntilNextWave
        {
            get
            {
                if (IsSpawningWave)
                    return 0f;

                if (initialDelayRemaining > 0f)
                    return initialDelayRemaining;

                return (1f - waveProgress) * GetCurrentWaveInterval();
            }
        }

        private void Awake()
        {
            if (!ValidateDependencies())
            {
                enabled = false;
                return;
            }

            initialDelayRemaining = GameBalanceConfig.Current.Waves.initialWaveDelay;
            upcomingDirection = GetRandomDirection();
        }

        private void Update()
        {
            if (IsSpawningWave)
            {
                UpdateWaveSpawning();
                UpdateUiNotification();
                return;
            }

            if (initialDelayRemaining > 0f)
            {
                initialDelayRemaining -= Time.deltaTime;

                if (initialDelayRemaining <= 0f)
                    BeginWave();

                UpdateUiNotification();
                return;
            }

            float interval = GetCurrentWaveInterval();
            waveProgress += Time.deltaTime / interval;

            if (waveProgress >= 1f)
                BeginWave();

            UpdateUiNotification();
        }

        private void BeginWave()
        {
            float threat = threatDirector != null
                ? threatDirector.TotalThreat
                : 0f;

            BuildWave(
                threat,
                CalculateWaveBudget(),
                CalculateEnemyCount());

            if (waveComposition.Count == 0)
            {
                ResetWaveCountdown();
                return;
            }

            WaveNumber++;
            activeDirection = upcomingDirection;
            BuildTacticalSchedule(activeDirection);
            nextEnemyIndex = 0;
            waveElapsed = 0f;
            IsSpawningWave = true;
            WaveStateChanged?.Invoke();
        }

        private void UpdateWaveSpawning()
        {
            waveElapsed += Time.deltaTime;

            while (nextEnemyIndex < pendingWave.Count &&
                   pendingWave[nextEnemyIndex].SpawnTime <= waveElapsed)
            {
                PendingEnemySpawn spawn = pendingWave[nextEnemyIndex];
                Spawn(spawn.Entry.Prefab, spawn.Direction);
                nextEnemyIndex++;
            }

            if (nextEnemyIndex >= pendingWave.Count)
            {
                IsSpawningWave = false;
                pendingWave.Clear();
                waveComposition.Clear();
                ResetWaveCountdown();
                WaveStateChanged?.Invoke();
            }
        }

        private void Spawn(
            EnemyController prefab,
            AttackDirection direction)
        {
            Vector3 position = arena.GetRandomEdgeWorldPosition(
                GetDirectionVector(direction),
                GameBalanceConfig.Current.Waves.spawnArcHalfAngle);
            EnemyController enemy = Instantiate(
                prefab,
                position,
                Quaternion.identity,
                enemiesContainer);

            enemy.Initialize(fallbackTarget);
        }

        private void BuildWave(
            float threat,
            int budget,
            int targetEnemyCount)
        {
            waveComposition.Clear();
            pendingWave.Clear();
            CollectEligibleEntries(threat);

            if (eligibleEntries.Count == 0)
            {
                EnemySpawnEntry fallback = GetLowestThreatEntry();

                if (fallback != null)
                    eligibleEntries.Add(fallback);
            }

            if (eligibleEntries.Count == 0)
                return;

            // Start with the cheapest enemy so every valid wave has a body.
            eligibleEntries.Sort((left, right) => left.Cost.CompareTo(right.Cost));
            EnemySpawnEntry cheapestEntry = eligibleEntries[0];
            targetEnemyCount = Mathf.Max(1, targetEnemyCount);
            int remainingBudget = Mathf.Max(
                budget,
                targetEnemyCount * cheapestEntry.Cost);
            TryAddToWave(
                cheapestEntry,
                targetEnemyCount,
                cheapestEntry.Cost,
                ref remainingBudget);

            // When the budget permits it, represent every unlocked enemy type.
            for (int index = 1; index < eligibleEntries.Count; index++)
            {
                TryAddToWave(
                    eligibleEntries[index],
                    targetEnemyCount,
                    cheapestEntry.Cost,
                    ref remainingBudget);
            }

            while (waveComposition.Count < targetEnemyCount)
            {
                int slotsAfterSelection =
                    targetEnemyCount - waveComposition.Count - 1;
                int affordableCost = remainingBudget -
                                     slotsAfterSelection * cheapestEntry.Cost;
                EnemySpawnEntry entry = ChooseAffordableEntry(affordableCost);

                if (entry == null)
                    entry = cheapestEntry;

                waveComposition.Add(entry);
                remainingBudget -= entry.Cost;
            }

            // Cheaper enemies form the first contact. More dangerous enemies
            // are assigned to delayed reinforcement slots below.
            waveComposition.Sort((left, right) =>
                left.Cost.CompareTo(right.Cost));
        }

        private void BuildTacticalSchedule(AttackDirection mainDirection)
        {
            pendingWave.Clear();

            int totalCount = waveComposition.Count;
            int reinforcementCount = totalCount >= 3
                ? Mathf.Max(1, Mathf.RoundToInt(totalCount * 0.2f))
                : 0;
            int flankCount = totalCount >= 2
                ? Mathf.Max(1, Mathf.RoundToInt(totalCount * 0.25f))
                : 0;

            int secondaryLimit = Mathf.Max(0, totalCount - 1);
            reinforcementCount = Mathf.Min(
                reinforcementCount,
                secondaryLimit);
            flankCount = Mathf.Min(
                flankCount,
                secondaryLimit - reinforcementCount);
            int mainCount = totalCount - flankCount - reinforcementCount;

            int flankOffset = UnityEngine.Random.value < 0.5f ? -1 : 1;
            AttackDirection flankDirection = OffsetDirection(
                mainDirection,
                flankOffset);
            AttackDirection reinforcementDirection = OffsetDirection(
                mainDirection,
                -flankOffset);

            int compositionIndex = 0;
            AddScheduledGroup(
                mainCount,
                mainDirection,
                0f,
                ref compositionIndex);
            AddScheduledGroup(
                flankCount,
                flankDirection,
                GameBalanceConfig.Current.Waves.flankDelay,
                ref compositionIndex);
            AddScheduledGroup(
                reinforcementCount,
                reinforcementDirection,
                GameBalanceConfig.Current.Waves.reinforcementDelay,
                ref compositionIndex);

            pendingWave.Sort((left, right) =>
                left.SpawnTime.CompareTo(right.SpawnTime));
        }

        private void AddScheduledGroup(
            int count,
            AttackDirection direction,
            float delay,
            ref int compositionIndex)
        {
            for (int index = 0; index < count; index++)
            {
                pendingWave.Add(new PendingEnemySpawn(
                    waveComposition[compositionIndex],
                    direction,
                    delay + index *
                    GameBalanceConfig.Current.Waves.spawnSpacing));
                compositionIndex++;
            }
        }

        private void CollectEligibleEntries(float threat)
        {
            eligibleEntries.Clear();

            foreach (EnemySpawnEntry entry in enemyTypes)
            {
                if (entry != null && entry.IsEligible(threat))
                    eligibleEntries.Add(entry);
            }
        }

        private void TryAddToWave(
            EnemySpawnEntry entry,
            int targetEnemyCount,
            int cheapestCost,
            ref int remainingBudget)
        {
            int slotsAfterSelection =
                targetEnemyCount - waveComposition.Count - 1;
            int reservedBudget = Mathf.Max(0, slotsAfterSelection) * cheapestCost;

            if (waveComposition.Count >= targetEnemyCount ||
                entry.Cost + reservedBudget > remainingBudget)
            {
                return;
            }

            waveComposition.Add(entry);
            remainingBudget -= entry.Cost;
        }

        private EnemySpawnEntry ChooseAffordableEntry(int remainingBudget)
        {
            float totalWeight = 0f;
            EnemySpawnEntry lastAffordable = null;

            foreach (EnemySpawnEntry entry in eligibleEntries)
            {
                if (entry.Cost > remainingBudget)
                    continue;

                totalWeight += entry.Weight;
                lastAffordable = entry;
            }

            if (lastAffordable == null || totalWeight <= 0f)
                return null;

            float roll = UnityEngine.Random.value * totalWeight;

            foreach (EnemySpawnEntry entry in eligibleEntries)
            {
                if (entry.Cost > remainingBudget)
                    continue;

                roll -= entry.Weight;

                if (roll <= 0f)
                    return entry;
            }

            return lastAffordable;
        }

        private EnemySpawnEntry GetLowestThreatEntry()
        {
            EnemySpawnEntry result = null;

            foreach (EnemySpawnEntry entry in enemyTypes)
            {
                if (entry?.Prefab == null ||
                    result != null && entry.MinimumThreat >= result.MinimumThreat)
                {
                    continue;
                }

                result = entry;
            }

            return result;
        }

        private int CalculateWaveBudget()
        {
            float normalizedThreat = threatDirector != null
                ? threatDirector.NormalizedThreat
                : 0f;
            return Mathf.RoundToInt(Mathf.Lerp(
                GameBalanceConfig.Current.Waves.minimumWaveBudget,
                GameBalanceConfig.Current.Waves.maximumWaveBudget,
                normalizedThreat));
        }

        private int CalculateEnemyCount()
        {
            float normalizedThreat = threatDirector != null
                ? threatDirector.NormalizedThreat
                : 0f;
            return Mathf.RoundToInt(Mathf.Lerp(
                GameBalanceConfig.Current.Waves.minimumEnemiesPerWave,
                GameBalanceConfig.Current.Waves.maximumEnemiesPerWave,
                normalizedThreat));
        }

        private float GetCurrentWaveInterval()
        {
            float normalizedThreat = threatDirector != null
                ? threatDirector.NormalizedThreat
                : 0f;
            return Mathf.Lerp(
                GameBalanceConfig.Current.Waves.maximumWaveInterval,
                GameBalanceConfig.Current.Waves.minimumWaveInterval,
                normalizedThreat);
        }

        private void ResetWaveCountdown()
        {
            waveProgress = 0f;
            upcomingDirection = GetRandomDirection(activeDirection);
        }

        private void UpdateUiNotification()
        {
            uiRefreshTimer -= Time.deltaTime;

            if (uiRefreshTimer > 0f)
                return;

            uiRefreshTimer = 0.1f;
            WaveStateChanged?.Invoke();
        }

        private static AttackDirection GetRandomDirection()
        {
            return (AttackDirection)UnityEngine.Random.Range(0, 8);
        }

        private static AttackDirection GetRandomDirection(
            AttackDirection previousDirection)
        {
            int offset = UnityEngine.Random.Range(1, 8);
            return (AttackDirection)(((int)previousDirection + offset) % 8);
        }

        private static AttackDirection OffsetDirection(
            AttackDirection direction,
            int offset)
        {
            return (AttackDirection)(((int)direction + offset + 8) % 8);
        }

        private static Vector2 GetDirectionVector(AttackDirection direction)
        {
            float angle = 90f - (int)direction * 45f;
            float radians = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        public static string GetDirectionLabel(AttackDirection direction)
        {
            return direction switch
            {
                AttackDirection.North => "N",
                AttackDirection.NorthEast => "NE",
                AttackDirection.East => "E",
                AttackDirection.SouthEast => "SE",
                AttackDirection.South => "S",
                AttackDirection.SouthWest => "SW",
                AttackDirection.West => "W",
                AttackDirection.NorthWest => "NW",
                _ => "?"
            };
        }

        private bool ValidateDependencies()
        {
            if (arena == null)
            {
                Debug.LogError(
                    $"{nameof(EnemySpawner)} needs an {nameof(ArenaController)}.",
                    this);
                return false;
            }

            foreach (EnemySpawnEntry entry in enemyTypes)
            {
                if (entry?.Prefab != null)
                    return true;
            }

            Debug.LogError(
                $"{nameof(EnemySpawner)} has no enemy prefabs in its spawn table.",
                this);
            return false;
        }

        [Serializable]
        private sealed class EnemySpawnEntry
        {
            [SerializeField]
            private EnemyController prefab;

            [SerializeField]
            private EnemyArchetype archetype;

            public EnemyController Prefab => prefab;
            public int Cost => Mathf.Max(
                1,
                archetype == EnemyArchetype.Biter
                    ? GameBalanceConfig.Current.Waves.biterCost
                    : GameBalanceConfig.Current.Waves.explosiveCost);
            public float Weight => Mathf.Max(
                0.01f,
                archetype == EnemyArchetype.Biter
                    ? GameBalanceConfig.Current.Waves.biterWeight
                    : GameBalanceConfig.Current.Waves.explosiveWeight);
            public float MinimumThreat => Mathf.Max(
                0f,
                archetype == EnemyArchetype.Biter
                    ? GameBalanceConfig.Current.Waves.biterMinimumThreat
                    : GameBalanceConfig.Current.Waves.explosiveMinimumThreat);

            public bool IsEligible(float threat)
            {
                return prefab != null && threat >= MinimumThreat;
            }
        }

        private readonly struct PendingEnemySpawn
        {
            public PendingEnemySpawn(
                EnemySpawnEntry entry,
                AttackDirection direction,
                float spawnTime)
            {
                Entry = entry;
                Direction = direction;
                SpawnTime = spawnTime;
            }

            public EnemySpawnEntry Entry { get; }
            public AttackDirection Direction { get; }
            public float SpawnTime { get; }
        }
    }
}
