using System.Collections;
using Arena;
using UnityEngine;

namespace Enemies
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField]
        private ArenaController arena;

        [SerializeField]
        private EnemyController enemyPrefab;

        [SerializeField]
        private Transform mobileBase;

        [SerializeField]
        private Transform enemiesContainer;

        [SerializeField, Min(0.1f)]
        private float spawnInterval = 2f;

        private IEnumerator Start()
        {
            yield return null;

            var delay = new WaitForSeconds(spawnInterval);

            while (enabled)
            {
                SpawnEnemy();
                yield return delay;
            }
        }

        private void SpawnEnemy()
        {
            Vector3 position = arena.GetRandomEdgeWorldPosition();

            EnemyController enemy = Instantiate(
                enemyPrefab,
                position,
                Quaternion.identity,
                enemiesContainer);

            enemy.Initialize(mobileBase);
        }
    }
}