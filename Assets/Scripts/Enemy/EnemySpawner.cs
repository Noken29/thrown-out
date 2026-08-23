using System;
using System.Collections.Generic;
using Arena;
using Core.Noise;
using UnityEngine;
using UnityEngine.Serialization;

namespace Enemies
{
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

        [Header("Pacing")]
        [FormerlySerializedAs("spawnInterval")]
        [SerializeField, Min(0.1f)]
        private float baseSpawnInterval = 10f;

        [SerializeField, Min(0f)]
        private float threatSpawnRateMultiplier = 0.015f;

        [SerializeField, Min(0f)]
        private float initialSpawnDelay = 3f;

        [SerializeField, Min(1)]
        private int maxSpawnsPerFrame = 3;

        private float elapsedTime;
        private float spawnBudget;
        private EnemySpawnEntry pendingEntry;

        private void Awake()
        {
            if (!ValidateDependencies())
                enabled = false;
        }

        private void Update()
        {
            elapsedTime += Time.deltaTime;

            if (elapsedTime < initialSpawnDelay)
                return;

            float threat = threatDirector != null
                ? threatDirector.TotalThreat
                : 0f;
            float spawnRate = 1f / baseSpawnInterval +
                              threat * threatSpawnRateMultiplier;

            spawnBudget = Mathf.Min(
                spawnBudget + spawnRate * Time.deltaTime,
                GetMaximumCost() * (maxSpawnsPerFrame + 1f));

            pendingEntry ??= ChooseEntry(threat);

            int spawnedThisFrame = 0;

            while (pendingEntry != null &&
                   spawnBudget >= pendingEntry.Cost &&
                   spawnedThisFrame < maxSpawnsPerFrame)
            {
                Spawn(pendingEntry.Prefab);
                spawnBudget -= pendingEntry.Cost;
                spawnedThisFrame++;
                pendingEntry = ChooseEntry(threat);
            }
        }

        private void Spawn(EnemyController prefab)
        {
            Vector3 position = arena.GetRandomEdgeWorldPosition();
            EnemyController enemy = Instantiate(
                prefab,
                position,
                Quaternion.identity,
                enemiesContainer);

            enemy.Initialize(fallbackTarget);
        }

        private EnemySpawnEntry ChooseEntry(float threat)
        {
            float totalWeight = 0f;
            EnemySpawnEntry lastEligible = null;

            foreach (EnemySpawnEntry entry in enemyTypes)
            {
                if (!entry.IsEligible(threat))
                    continue;

                totalWeight += entry.Weight;
                lastEligible = entry;
            }

            if (lastEligible == null || totalWeight <= 0f)
                return null;

            float roll = UnityEngine.Random.value * totalWeight;

            foreach (EnemySpawnEntry entry in enemyTypes)
            {
                if (!entry.IsEligible(threat))
                    continue;

                roll -= entry.Weight;

                if (roll <= 0f)
                    return entry;
            }

            return lastEligible;
        }

        private int GetMaximumCost()
        {
            int maximumCost = 1;

            foreach (EnemySpawnEntry entry in enemyTypes)
            {
                if (entry?.Prefab != null)
                    maximumCost = Mathf.Max(maximumCost, entry.Cost);
            }

            return maximumCost;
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

            [SerializeField, Min(1)]
            private int cost = 1;

            [SerializeField, Min(0.01f)]
            private float weight = 1f;

            [SerializeField, Min(0f)]
            private float minimumThreat;

            public EnemyController Prefab => prefab;
            public int Cost => Mathf.Max(1, cost);
            public float Weight => Mathf.Max(0.01f, weight);

            public bool IsEligible(float threat)
            {
                return prefab != null && threat >= minimumThreat;
            }
        }
    }
}
