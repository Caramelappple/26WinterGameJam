using DevLib.InputSO;
using UnityEngine;

namespace UI
{
    public sealed class InventoryMenu : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private UIInputSO input;
        [SerializeField] private UIManager manager;
        [SerializeField] private UIPanel panel;

        private void OnEnable() => input.OnKeyPressInventory += HandleOpenKey;

        private void OnDisable() => input.OnKeyPressInventory -= HandleOpenKey;

        private void HandleOpenKey()
        {
            if (manager.IsTop(panel))
            {
                manager.Close(panel);
                return;
            }

            if (manager.IsOpen) return;

            manager.Open(panel);
        }
    }
}
