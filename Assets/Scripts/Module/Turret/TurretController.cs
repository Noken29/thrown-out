using System.Collections.Generic;
using Balance;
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

        [SerializeField]
        private GameObject projectilePrefab;

        [SerializeField]
        private Transform projectileContainer;

        [SerializeField]
        private List<Transform> projectileSpawnPoints = new();

        [Header("Presentation")]
        [SerializeField]
        private SpriteRenderer turretRenderer;

        [SerializeField]
        private List<Sprite> fireAnimationFrames = new();

        private float timeUntilNextShot;
        private float fireAnimationElapsed;
        private float fireAnimationFrameDuration;
        private bool fireAnimationPlaying;

        private void Awake()
        {
            if (ammoStorage == null)
                ammoStorage = GetComponentInParent<AmmoStorage>();

            if (turretRenderer == null)
                turretRenderer = GetComponent<SpriteRenderer>();

            if (!ValidateDependencies())
                enabled = false;
        }

        private void Start()
        {
            ResetFireAnimation();
        }

        private void Update()
        {
            RotateTowardsPointer();
            timeUntilNextShot = Mathf.Max(
                0f,
                timeUntilNextShot - Time.deltaTime);

            UpdateFireAnimation(Time.deltaTime);

            if (gameInput.FireHeld &&
                timeUntilNextShot <= 0f &&
                Fire())
            {
                timeUntilNextShot = 1f / Mathf.Max(
                    0.1f,
                    GameBalanceConfig.Current.Combat.turretVolleysPerSecond);
            }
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

        private bool Fire()
        {
            int projectileCount = GetValidSpawnPointCount();

            if (projectileCount == 0)
                return false;

            int requiredAmmo = projectileCount * Mathf.Max(
                1,
                GameBalanceConfig.Current.Combat.ammoPerProjectile);

            if (!ammoStorage.TryConsume(ammoType, requiredAmmo))
                return false;

            foreach (Transform spawnPoint in projectileSpawnPoints)
            {
                if (spawnPoint != null)
                    SpawnProjectile(spawnPoint);
            }

            PlayFireAnimation();

            return true;
        }

        private void PlayFireAnimation()
        {
            if (turretRenderer == null || fireAnimationFrames.Count == 0)
                return;

            float volleysPerSecond = Mathf.Max(
                0.1f,
                GameBalanceConfig.Current.Combat.turretVolleysPerSecond);

            fireAnimationFrameDuration =
                1f / volleysPerSecond / fireAnimationFrames.Count;
            fireAnimationElapsed = 0f;
            fireAnimationPlaying = true;
            turretRenderer.sprite = fireAnimationFrames[0];
        }

        private void UpdateFireAnimation(float deltaTime)
        {
            if (!fireAnimationPlaying || turretRenderer == null)
                return;

            fireAnimationElapsed += deltaTime;
            int frameIndex = Mathf.FloorToInt(
                fireAnimationElapsed /
                Mathf.Max(0.001f, fireAnimationFrameDuration));

            if (frameIndex >= fireAnimationFrames.Count)
            {
                ResetFireAnimation();
                return;
            }

            turretRenderer.sprite = fireAnimationFrames[frameIndex];
        }

        private void ResetFireAnimation()
        {
            fireAnimationPlaying = false;
            fireAnimationElapsed = 0f;

            if (turretRenderer == null || fireAnimationFrames.Count == 0)
                return;

            turretRenderer.sprite = fireAnimationFrames[0];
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
