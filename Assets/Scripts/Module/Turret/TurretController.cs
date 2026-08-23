using System.Collections.Generic;
using Core.Ammo;
using Core.Health;
using Core.Projectile;
using MobileBase;
using UnityEngine;

namespace Module.Turret
{
    [DisallowMultipleComponent]
    public sealed class TurretController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        private GameInput gameInput;

        [SerializeField]
        private AmmoStorage ammoStorage;

        [Header("Weapon")]
        [SerializeField]
        private AmmoType ammoType = AmmoType.CannonShell;

        [SerializeField, Min(1)]
        private int ammoPerProjectile = 1;

        [SerializeField]
        private GameObject projectilePrefab;

        [SerializeField]
        private Transform projectileContainer;

        [SerializeField]
        private List<Transform> projectileSpawnPoints = new();

        private void Awake()
        {
            if (ammoStorage == null)
                ammoStorage = GetComponentInParent<AmmoStorage>();

            if (!ValidateDependencies())
                enabled = false;
        }

        private void Update()
        {
            RotateTowardsPointer();

            if (gameInput.FirePressedThisFrame)
                Fire();
        }

        private void RotateTowardsPointer()
        {
            Vector2 direction =
                gameInput.MouseWorldPosition - (Vector2)transform.position;

            if (direction.sqrMagnitude < 0.0001f)
                return;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
        }

        private void Fire()
        {
            int projectileCount = GetValidSpawnPointCount();

            if (projectileCount == 0)
                return;

            int requiredAmmo = projectileCount * ammoPerProjectile;

            if (!ammoStorage.TryConsume(ammoType, requiredAmmo))
                return;

            foreach (Transform spawnPoint in projectileSpawnPoints)
            {
                if (spawnPoint != null)
                    SpawnProjectile(spawnPoint);
            }
        }

        private void SpawnProjectile(Transform spawnPoint)
        {
            Vector2 origin = spawnPoint.position;
            Vector2 direction = gameInput.MouseWorldPosition - origin;

            if (direction.sqrMagnitude < 0.0001f)
                direction = transform.up;

            direction.Normalize();

            GameObject projectileObject = Instantiate(
                projectilePrefab,
                spawnPoint.position,
                spawnPoint.rotation,
                projectileContainer);

            IProjectile projectile =
                projectileObject.GetComponent<IProjectile>();
            projectile.Launch(Team.Player, direction);
        }

        private int GetValidSpawnPointCount()
        {
            int count = 0;

            foreach (Transform spawnPoint in projectileSpawnPoints)
            {
                if (spawnPoint != null)
                    count++;
            }

            return count;
        }

        private bool ValidateDependencies()
        {
            if (gameInput == null || ammoStorage == null)
            {
                Debug.LogError(
                    $"{nameof(TurretController)} needs input and ammo storage references.",
                    this);
                return false;
            }

            if (projectilePrefab == null ||
                projectilePrefab.GetComponent<IProjectile>() == null)
            {
                Debug.LogError(
                    "Projectile prefab is missing or does not implement " +
                    $"{nameof(IProjectile)}.",
                    this);
                return false;
            }

            if (GetValidSpawnPointCount() == 0)
            {
                Debug.LogError(
                    $"{nameof(TurretController)} needs at least one spawn point.",
                    this);
                return false;
            }

            return true;
        }
    }
}
