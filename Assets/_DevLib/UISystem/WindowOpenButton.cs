using UnityEngine;
using UnityEngine.UI;

namespace DevLib.UISystem
{
    [RequireComponent(typeof(Button))]
    public sealed class WindowOpenButton : MonoBehaviour
    {
        [SerializeField] private WindowManager windows;
        [SerializeField] private GameObject window;

        private Button _button;

        private void Awake() => _button = GetComponent<Button>();

        private void OnEnable() => _button.onClick.AddListener(HandleClick);

        private void OnDisable() => _button.onClick.RemoveListener(HandleClick);

        private void HandleClick() => windows.Open(window);
    }
}
