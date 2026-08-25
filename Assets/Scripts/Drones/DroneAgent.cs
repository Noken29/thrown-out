using System;
using Arena;
using Core;
using Core.Health;
using UnityEngine;

namespace Drones
{
    [RequireComponent(typeof(Rigidbody2D), typeof(HealthController))]
    public abstract class DroneAgent : MonoBehaviour
    {
        private const float DirectionThreshold = 0.0001f;

        [Header("Shared drone dependencies")]
        [SerializeField]
        private HealthController healthController;

        [SerializeField]
        private DroneAnimationView animationView;

        [Header("Flight")]
        [SerializeField, Min(0f)]
        private float flightSpeed = 5f;

        [SerializeField, Min(0f)]
        private float deathVisualDuration = 0.15f;

        private Rigidbody2D rb;
        private bool initialized;
        private bool dead;
        private bool homeProtected;
        private bool storedAtHome;

        protected DroneLaunchContext Context { get; private set; }
        protected HealthController Health => healthController;
        protected Vector2 Position => rb.position;
        protected bool IsDead => dead;
        protected bool IsStoredAtHome => storedAtHome;

        public event Action<DroneAgent> Released;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            if (healthController == null)
                healthController = GetComponent<HealthController>();

            if (animationView == null)
                animationView = GetComponent<DroneAnimationView>();

            healthController.Dead += OnDead;
        }

        public void Initialize(DroneLaunchContext context)
        {
            if (initialized)
                throw new InvalidOperationException(
                    $"{name} has already been initialized.");

            Context = context;
            initialized = true;
            animationView?.SetFlying();
            OnLaunched();
        }

        protected abstract void OnLaunched();

        protected bool FlyTowards(Vector2 destination, float arrivalDistance)
        {
            if (!initialized || dead)
                return false;

            Vector2 offset = destination - rb.position;

            if (offset.sqrMagnitude <= arrivalDistance * arrivalDistance)
            {
                StopFlight();
                return true;
            }

            Vector2 direction = offset.normalized;
            rb.linearVelocity = direction * flightSpeed;

            if (direction.sqrMagnitude > DirectionThreshold)
                animationView?.Face(direction);

            animationView?.SetFlying();
            return false;
        }

        protected void StopFlight()
        {
            if (rb == null)
                return;

            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        protected void SetWorkingVisual(bool working)
        {
            if (working)
                animationView?.SetWorking();
            else
                animationView?.SetFlying();
        }

        protected void SetHomeProtection(bool protectedAtHome)
        {
            if (homeProtected == protectedAtHome || healthController == null)
                return;

            homeProtected = protectedAtHome;
            healthController.SetInvulnerable(this, protectedAtHome);
        }

        protected void SetStoredAtHome(bool stored)
        {
            if (storedAtHome == stored || dead)
                return;

            storedAtHome = stored;
            StopFlight();
            SetHomeProtection(stored);

            if (rb != null)
            {
                if (stored)
                {
                    rb.simulated = false;
                }
                else
                {
                    if (Context.HomePoint != null)
                    {
                        Vector3 homePosition = Context.HomePoint.position;
                        transform.position = new Vector3(
                            homePosition.x,
                            homePosition.y,
                            transform.position.z);
                        rb.position = homePosition;
                    }

                    rb.simulated = true;
                    rb.WakeUp();
                    Physics2D.SyncTransforms();
                }
            }

            foreach (Collider2D droneCollider in
                     GetComponentsInChildren<Collider2D>(true))
            {
                droneCollider.enabled = !stored;
            }

            animationView?.SetVisible(!stored);

            if (!stored)
                animationView?.SetFlying();
        }

        private void OnDead()
        {
            if (dead)
                return;

            dead = true;
            StopFlight();
            animationView?.SetDead();
            rb.simulated = false;

            foreach (Collider2D droneCollider in
                     GetComponentsInChildren<Collider2D>())
            {
                droneCollider.enabled = false;
            }

            enabled = false;
            Destroy(gameObject, deathVisualDuration);
        }

        protected virtual void OnDestroy()
        {
            storedAtHome = false;
            SetHomeProtection(false);

            if (healthController != null)
                healthController.Dead -= OnDead;

            Released?.Invoke(this);
        }
    }

    public readonly struct DroneLaunchContext
    {
        public Transform HomePoint { get; }
        public ResourceStorage HomeStorage { get; }
        public ArenaController Arena { get; }
        public DroneBay HomeBay { get; }

        public DroneLaunchContext(
            Transform homePoint,
            ResourceStorage homeStorage,
            ArenaController arena,
            DroneBay homeBay)
        {
            HomePoint = homePoint;
            HomeStorage = homeStorage;
            Arena = arena;
            HomeBay = homeBay;
        }
    }
}
