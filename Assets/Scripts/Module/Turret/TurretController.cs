using Core.Ammo;
using Core.Health;
using Core.Projectile;
using MobileBase;
using UnityEngine;

namespace Module.Turret
{
    public sealed class TurretController : MonoBehaviour
    {
        [SerializeField]
        private GameInput gameInput;

        [SerializeField]
        private AmmoStorage ammoStorage;

        [SerializeField]
        private AmmoType ammoType = AmmoType.CannonShell;

        [SerializeField, Min(1)]
        private int ammoPerVolley = 2;

        [SerializeField]
        private GameObject projectiles;

        [SerializeField]
        private GameObject projectilePrefab;

        [SerializeField]
        private GameObject projectileSpawnPoint1;

        [SerializeField]
        private GameObject projectileSpawnPoint2;

        private void Awake()
        {
            if (gameInput == null)
                gameInput = FindAnyObjectByType<GameInput>();

            if (ammoStorage == null)
                ammoStorage = GetComponentInParent<AmmoStorage>();
        }

        private void Update()
        {
            if (gameInput == null)
                return;

            Rotate();

            if (gameInput.FirePressedThisFrame)
                Fire();
        }

        private void Rotate()
        {
            Vector2 direction = gameInput.MouseWorldPosition - (Vector2)transform.position;

            if (direction.sqrMagnitude < 0.0001f)
                return;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
        }

        private void Fire()
        {
            if (projectilePrefab == null)
            {
                Debug.LogError("Projectile Prefab is not assigned.", this);
                return;
            }

            if (ammoStorage == null || !ammoStorage.TryConsume(ammoType, ammoPerVolley))
                return;

            if (projectileSpawnPoint1 != null)
                SpawnProjectile(projectileSpawnPoint1);

            if (projectileSpawnPoint2 != null)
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
