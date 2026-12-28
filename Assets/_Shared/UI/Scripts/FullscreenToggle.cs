using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    [RequireComponent(typeof(Toggle))]
    public sealed class FullscreenToggle : MonoBehaviour
    {
        public const string Key = "Fullscreen";

        private Toggle _toggle;

        private void Awake() => _toggle = GetComponent<Toggle>();

        private void OnEnable()
        {
            _toggle.SetIsOnWithoutNotify(Screen.fullScreen);
            _toggle.onValueChanged.AddListener(HandleValueChanged);
        }

        private void OnDisable()
        {
            _toggle.onValueChanged.RemoveListener(HandleValueChanged);
            PlayerPrefs.Save();
        }

        private void HandleValueChanged(bool isOn)
        {
            Screen.fullScreen = isOn;
            PlayerPrefs.SetInt(Key, isOn ? 1 : 0);
        }
    }
}
