using Arena.Cell;
using Core;
using Core.Health;
using Core.Projectile;
using MobileBase;
using UnityEngine;

namespace Module.Turret
{
    public class TurretController : MonoBehaviour
    {
        [SerializeField] 
        public GameInput gameInput;

        [SerializeField]
        public ResourceStorage resourceStorage;

        [SerializeField, Min(1)] 
        public int fireCost;
        
        [SerializeField]
        private GameObject projectiles;
        [SerializeField]
        private GameObject projectilePrefab;
        [SerializeField]
        private GameObject projectileSpawnPoint1;
        [SerializeField]
        private GameObject projectileSpawnPoint2;
        
        void Update()
        {
            Rotate();
            
            if (gameInput.FirePressedThisFrame)
                Fire();
        }

        private void Rotate()
        {
            Vector2 direction = new Vector2(
                gameInput.MouseWorldPosition.x - transform.position.x,
                gameInput.MouseWorldPosition.y - transform.position.y
            );

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            
            transform.rotation = Quaternion.Euler(0, 0, angle - 90);
        }
        
        private void Fire()
        {
            int fireCost = 1;
            if (resourceStorage.GetAmount(ResourceType.Metal) < fireCost)
                return;
            
            resourceStorage.Remove(ResourceType.Metal, fireCost);
            
            if (projectilePrefab == null)
            {
                Debug.LogError("Projectile Prefab is not assigned.", this);
                return;
            }

            SpawnProjectile(projectileSpawnPoint1);
            SpawnProjectile(projectileSpawnPoint2);
        }

        private void SpawnProjectile(GameObject projectileSpawnPoint)
        {
            Vector2 origin = projectileSpawnPoint.transform.position;
            Vector2 direction = gameInput.MouseWorldPosition - origin;

            if (direction.sqrMagnitude < 0.0001f)
                return;

            direction.Normalize();
            Transform parent = projectiles != null ? projectiles.transform : null;

            GameObject projectileObject = Instantiate(
                projectilePrefab,
                projectileSpawnPoint.transform.position,
                projectileSpawnPoint.transform.rotation,
                parent);

            if (projectileObject.TryGetComponent(out CannonShell cannonShell))
            {
                cannonShell.Launch(Team.Player, direction);
                return;
            }

            Debug.LogError(
                $"Projectile prefab '{projectilePrefab.name}' has no {nameof(CannonShell)} component.",
                projectilePrefab);
            Destroy(projectileObject);
        }
    }
}