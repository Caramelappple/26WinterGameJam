using UnityEngine;
using UnityEngine.UI;

namespace DevLib.UISystem
{
    [RequireComponent(typeof(Button))]
    public sealed class WindowCloseButton : MonoBehaviour
    {
        [SerializeField] private WindowManager windows;

        private Button _button;

        private void Awake() => _button = GetComponent<Button>();

        private void OnEnable() => _button.onClick.AddListener(windows.CloseTop);

        private void OnDisable() => _button.onClick.RemoveListener(windows.CloseTop);
    }
}
