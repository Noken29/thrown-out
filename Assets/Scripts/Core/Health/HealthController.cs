using UnityEngine;

namespace Core.Health
{
    public class HealthController : MonoBehaviour
    {
        [SerializeField, Min(1)] 
        public int initialHealthAmount = 100;

        [SerializeField] 
        public Team team;

        private int _remainingHealthAmount;

        public event System.Action<int> HealthChanged;
        public event System.Action DamageReceived;
        public event System.Action Healed;
        public event System.Action Dead;
        
        public void Start()
        {
            _remainingHealthAmount = initialHealthAmount;
            HealthChanged += (int healthAmount) => {};
            DamageReceived += () => {};
            Healed += () => {};
            Dead += () => {};
        }
        
        public void ApplyDamage(int damageAmount)
        {
            _remainingHealthAmount -= damageAmount;
            if (_remainingHealthAmount <= 0)
            {
                _remainingHealthAmount = 0;
            }
            HealthChanged?.Invoke(_remainingHealthAmount);
            DamageReceived?.Invoke();

            if (_remainingHealthAmount == 0)
            {
                Dead?.Invoke();
            }
        }

        public void ApplyHeal(int healAmount)
        {
            _remainingHealthAmount += healAmount;
            if (_remainingHealthAmount > initialHealthAmount)
            {
                _remainingHealthAmount = initialHealthAmount;
            }
            HealthChanged?.Invoke(_remainingHealthAmount);
            Healed?.Invoke();
        }
    }
}