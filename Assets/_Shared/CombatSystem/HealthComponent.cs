
using DevLib.ModuleSystem;
using UnityEngine;

namespace CombatSystem
{
    public class HealthComponent : MonoModule
    {
        [field: SerializeField] public float MaxHealth { get; private set; } = 50f;

        public delegate void HealthChange(float before, float current, float max);
        public event HealthChange OnHealthChanged;
        public event System.Action OnDead;
        //TakeDamage로 맞았을 때만. 회복이나 저장 불러오기와 구분한다
        public event System.Action<float> OnDamaged;

        [field: SerializeField] public bool CanIStateGetDamaged { private get; set; } = true;

        public bool IsAlive { get; private set; }

        [SerializeField] private float _currentHealth;

        public float CurrentHealth
        {
            get => _currentHealth;
            set
            {
                float before = _currentHealth;
                _currentHealth = Mathf.Clamp(value, 0f, MaxHealth);
                if (_currentHealth <= 0f)
                    IsAlive = false;
                if(!Mathf.Approximately(before, _currentHealth))
                    OnHealthChanged?.Invoke(before, _currentHealth, MaxHealth);
            }
        }

        private void Start()
        {
            Revive();
        }


        public void SetMaxHealth(float value)
        {
            MaxHealth = value;
            float before = _currentHealth;
            _currentHealth = Mathf.Min(_currentHealth, MaxHealth);
            OnHealthChanged?.Invoke(before, _currentHealth, MaxHealth);
        }

        public void Revive()
        {
            CurrentHealth = MaxHealth;
            IsAlive = true;
        }

        public void TakeDamage(float damage)
        {
            if (!CanIStateGetDamaged)
                return;

            if (!IsAlive)
                return;

            CurrentHealth -= damage;
            OnDamaged?.Invoke(damage);
            if(CurrentHealth <= 0)
                OnDead?.Invoke();
        }
    }
}