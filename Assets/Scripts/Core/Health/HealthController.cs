using System;
using System.Collections.Generic;
using Balance;
using UnityEngine;
using UnityEngine.Serialization;

namespace Core.Health
{
    public enum HealthBalanceRole
    {
        Custom = 0,
        MobileBase = 1,
        Biter = 2,
        ExplosiveEnemy = 3,
        MiningDrone = 4,
        ExplosiveDrone = 5
    }

    [DisallowMultipleComponent]
    public sealed class HealthController : MonoBehaviour
    {
        [FormerlySerializedAs("initialHealthAmount")]
        [SerializeField, Min(1)]
        private int maxHealth = 100;

        [SerializeField]
        private HealthBalanceRole balanceRole;

        [SerializeField]
        private Team team;

        private int currentHealth;
        private bool initialized;
        private readonly HashSet<object> invulnerabilitySources = new();

        public int MaxHealth => maxHealth;
        public int CurrentHealth => initialized ? currentHealth : maxHealth;
        public int RemainingHealthAmount => CurrentHealth;
        public Team Team => team;
        public bool IsDead => CurrentHealth <= 0;
        public bool IsInvulnerable => invulnerabilitySources.Count > 0;

        public event Action<int> HealthChanged;
        public event Action DamageReceived;
        public event Action Healed;
        public event Action Dead;

        private void Awake()
        {
            maxHealth = ResolveMaxHealth();
            currentHealth = maxHealth;
            initialized = true;
        }

        private int ResolveMaxHealth()
        {
            CombatBalance combat = GameBalanceConfig.Current.Combat;

            return balanceRole switch
            {
                HealthBalanceRole.MobileBase => combat.baseMaxHealth,
                HealthBalanceRole.Biter => combat.biterMaxHealth,
                HealthBalanceRole.ExplosiveEnemy => combat.explosiveMaxHealth,
                HealthBalanceRole.MiningDrone => combat.miningDroneMaxHealth,
                HealthBalanceRole.ExplosiveDrone => combat.explosiveDroneMaxHealth,
                _ => maxHealth
            };
        }

        private void OnValidate()
        {
            maxHealth = Mathf.Max(1, maxHealth);
        }

        public int ApplyDamage(int requestedDamage)
        {
            if (requestedDamage <= 0 || IsDead || IsInvulnerable)
                return 0;

            int appliedDamage = Mathf.Min(requestedDamage, currentHealth);
            currentHealth -= appliedDamage;
            HealthChanged?.Invoke(CurrentHealth);
            DamageReceived?.Invoke();

            if (IsDead)
                Dead?.Invoke();

            return appliedDamage;
        }

        public int ApplyHeal(int requestedHealing)
        {
            if (requestedHealing <= 0 || IsDead)
                return 0;

            int appliedHealing = Mathf.Min(
                requestedHealing,
                maxHealth - CurrentHealth);

            if (appliedHealing <= 0)
                return 0;

            currentHealth += appliedHealing;
            HealthChanged?.Invoke(CurrentHealth);
            Healed?.Invoke();
            return appliedHealing;
        }

        public void Kill()
        {
            if (IsDead)
                return;

            currentHealth = 0;
            HealthChanged?.Invoke(CurrentHealth);
            DamageReceived?.Invoke();
            Dead?.Invoke();
        }

        public void SetInvulnerable(object source, bool value)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            if (value)
                invulnerabilitySources.Add(source);
            else
                invulnerabilitySources.Remove(source);
        }
    }
}
