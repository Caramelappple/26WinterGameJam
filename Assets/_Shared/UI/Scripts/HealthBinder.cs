using CombatSystem;
using UnityEngine;
using UnityEngine.Events;

namespace UI
{
    public sealed class HealthBinder : MonoBehaviour
    {
        [SerializeField] private HealthComponent health;
        [SerializeField] private UnityEvent<float, float> onChanged;

        private void OnEnable() => health.OnHealthChanged += HandleChanged;

        private void OnDisable() => health.OnHealthChanged -= HandleChanged;

        private void Start() => onChanged.Invoke(health.CurrentHealth, health.MaxHealth);

        private void HandleChanged(float before, float current, float max) => onChanged.Invoke(current, max);
    }
}
