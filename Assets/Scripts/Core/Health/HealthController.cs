using UnityEngine;

namespace Core.Health
{
    public class HealthController : MonoBehaviour
    {
        [SerializeField, Min(1)] 
        public int initialHealthAmount = 100;

        [SerializeField] 
        public Team team;

        public int RemainingHealthAmount { get; private set; }

        public event System.Action<int> HealthChanged;
        public event System.Action DamageReceived;
        public event System.Action Healed;
        public event System.Action Dead;
        
        private void Awake()
        {
            RemainingHealthAmount = initialHealthAmount;
        }
        
        public void ApplyDamage(int damageAmount)
        {
            if (damageAmount <= 0 || RemainingHealthAmount <= 0)
                return;

            RemainingHealthAmount = Mathf.Max(0, RemainingHealthAmount - damageAmount);
            HealthChanged?.Invoke(RemainingHealthAmount);
            DamageReceived?.Invoke();

            if (RemainingHealthAmount == 0)
                Dead?.Invoke();
        }

        public void ApplyHeal(int healAmount)
        {
            if (healAmount <= 0 || RemainingHealthAmount <= 0)
                return;

            RemainingHealthAmount = Mathf.Min(
                initialHealthAmount,
                RemainingHealthAmount + healAmount);
            HealthChanged?.Invoke(RemainingHealthAmount);
            Healed?.Invoke();
        }
    }
}
