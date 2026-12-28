using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    [RequireComponent(typeof(Button))]
    public sealed class PanelCloseButton : MonoBehaviour
    {
        private Button _button;
        private UIManager _manager;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _manager = GetComponentInParent<UIManager>();
        }

        private void OnEnable() => _button.onClick.AddListener(_manager.CloseTop);

        private void OnDisable() => _button.onClick.RemoveListener(_manager.CloseTop);
    }
}
