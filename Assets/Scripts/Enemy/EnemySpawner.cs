using System.Collections.Generic;
using Arena;
using Core.Noise;
using UnityEngine;
using UnityEngine.Serialization;

namespace Enemies
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField]
        private ArenaController arena;

        [SerializeField]
        private EnemyController enemyPrefab;

        [SerializeField]
        private List<EnemyController> enemyPrefabs = new();

        [SerializeField]
        private Transform mobileBase;

        [SerializeField]
        private Transform enemiesContainer;

        [FormerlySerializedAs("spawnInterval")]
        [SerializeField, Min(0.1f)]
        private float baseSpawnInterval = 10f;

        [SerializeField]
        private ThreatDirector threatDirector;

        [SerializeField, Min(0f)]
        private float threatSpawnRateMultiplier = 0.015f;

        [SerializeField, Min(0f)]
        private float initialSpawnDelay = 3f;

        [SerializeField, Min(1)]
        private int maxSpawnsPerFrame = 3;

        private float elapsedTime;
        private float spawnBudget;
        private EnemyController pendingEnemyPrefab;

        private void Start()
        {
            if (threatDirector == null)
                threatDirector = FindAnyObjectByType<ThreatDirector>();
        }

        private void Update()
        {
            elapsedTime += Time.deltaTime;

            if (elapsedTime < initialSpawnDelay)
                return;

            float threat = threatDirector != null ? threatDirector.TotalThreat : 0f;
            float spawnRate = 1f / Mathf.Max(0.1f, baseSpawnInterval) +
                              threat * threatSpawnRateMultiplier;

            int maximumCost = GetMaximumSpawnCost();

            spawnBudget = Mathf.Min(
                spawnBudget + spawnRate * Time.deltaTime,
                maximumCost * (maxSpawnsPerFrame + 1f));

            if (pendingEnemyPrefab == null)
                pendingEnemyPrefab = ChooseEnemyPrefab();

            int spawnedThisFrame = 0;

            while (pendingEnemyPrefab != null &&
                   spawnBudget >= pendingEnemyPrefab.SpawnCost &&
                   spawnedThisFrame < maxSpawnsPerFrame)
            {
                int cost = pendingEnemyPrefab.SpawnCost;

                if (!SpawnEnemy(pendingEnemyPrefab))
                    break;

                spawnBudget -= cost;
                spawnedThisFrame++;
                pendingEnemyPrefab = ChooseEnemyPrefab();
            }
        }

        private bool SpawnEnemy(EnemyController prefab)
        {
            if (arena == null || prefab == null)
                return false;

            Vector3 position = arena.GetRandomEdgeWorldPosition();

            EnemyController enemy = Instantiate(
                prefab,
                position,
                Quaternion.identity,
                enemiesContainer);

            enemy.Initialize(mobileBase);
            return true;
        }

        private EnemyController ChooseEnemyPrefab()
        {
            float totalWeight = 0f;

            foreach (EnemyController prefab in GetAvailablePrefabs())
                totalWeight += prefab.SpawnWeight;

            if (totalWeight <= 0f)
                return null;

            float roll = Random.value * totalWeight;

            foreach (EnemyController prefab in GetAvailablePrefabs())
            {
                roll -= prefab.SpawnWeight;

                if (roll <= 0f)
                    return prefab;
            }

            return enemyPrefab;
        }

        private int GetMaximumSpawnCost()
        {
            int maximumCost = 1;

            foreach (EnemyController prefab in GetAvailablePrefabs())
                maximumCost = Mathf.Max(maximumCost, prefab.SpawnCost);

            return maximumCost;
        }

        private IEnumerable<EnemyController> GetAvailablePrefabs()
        {
            bool hasListEntry = false;

            foreach (EnemyController prefab in enemyPrefabs)
            {
                if (prefab == null)
                    continue;

                hasListEntry = true;
                yield return prefab;
            }

            if (!hasListEntry && enemyPrefab != null)
                yield return enemyPrefab;
        }
    }
}
