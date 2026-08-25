using System.Collections.Generic;
using UnityEngine;

namespace Core.Health
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HealthController))]
    public sealed class CombatTarget : MonoBehaviour
    {
        private static readonly List<CombatTarget> ActiveTargets = new();

        [SerializeField]
        private HealthController healthController;

        [SerializeField]
        private Transform targetPoint;

        public HealthController Health => healthController;
        public Transform TargetTransform => targetPoint != null
            ? targetPoint
            : transform;
        public Vector2 Position => TargetTransform.position;
        public bool IsAvailable =>
            isActiveAndEnabled && healthController != null && !healthController.IsDead;

        private void Awake()
        {
            if (healthController == null)
                healthController = GetComponent<HealthController>();
        }

        private void OnEnable()
        {
            ActiveTargets.RemoveAll(target => target == null);

            if (!ActiveTargets.Contains(this))
                ActiveTargets.Add(this);
        }

        private void OnDisable()
        {
            ActiveTargets.Remove(this);
        }

        public static CombatTarget FindClosest(
            Team team,
            Vector2 origin,
            float maximumDistance)
        {
            float closestDistanceSquared = maximumDistance * maximumDistance;
            CombatTarget closest = null;

            for (int index = ActiveTargets.Count - 1; index >= 0; index--)
            {
                CombatTarget candidate = ActiveTargets[index];

                if (candidate == null)
                {
                    ActiveTargets.RemoveAt(index);
                    continue;
                }

                if (!candidate.IsAvailable || candidate.Health.Team != team)
                    continue;

                float distanceSquared =
                    (candidate.Position - origin).sqrMagnitude;

                if (distanceSquared >= closestDistanceSquared)
                    continue;

                closestDistanceSquared = distanceSquared;
                closest = candidate;
            }

            return closest;
        }

        public static CombatTarget FindHighestHealth(
            Team team,
            Vector2 origin,
            float maximumDistance)
        {
            float maximumDistanceSquared = maximumDistance * maximumDistance;
            float bestDistanceSquared = float.MaxValue;
            int bestHealth = -1;
            CombatTarget bestTarget = null;

            for (int index = ActiveTargets.Count - 1; index >= 0; index--)
            {
                CombatTarget candidate = ActiveTargets[index];

                if (candidate == null)
                {
                    ActiveTargets.RemoveAt(index);
                    continue;
                }

                if (!candidate.IsAvailable || candidate.Health.Team != team)
                    continue;

                float distanceSquared =
                    (candidate.Position - origin).sqrMagnitude;

                if (distanceSquared > maximumDistanceSquared)
                    continue;

                int health = candidate.Health.CurrentHealth;

                if (health < bestHealth ||
                    health == bestHealth &&
                    distanceSquared >= bestDistanceSquared)
                {
                    continue;
                }

                bestHealth = health;
                bestDistanceSquared = distanceSquared;
                bestTarget = candidate;
            }

            return bestTarget;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            ActiveTargets.Clear();
        }
    }
}
