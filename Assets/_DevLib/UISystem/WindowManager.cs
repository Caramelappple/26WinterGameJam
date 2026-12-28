using System.Collections.Generic;
using DevLib.InputSO;
using UnityEngine;

namespace DevLib.UISystem
{
    public sealed class WindowManager : MonoBehaviour
    {
        [SerializeField] private UIInputSO input;

        private readonly Stack<GameObject> _windows = new();

        private void OnEnable() => input.OnKeyPressCancel += CloseTop;

        private void OnDisable()
        {
            input.OnKeyPressCancel -= CloseTop;
            Time.timeScale = 1f;
        }

        public void Open(GameObject window)
        {
            if (_windows.Contains(window)) return;

            window.SetActive(true);
            _windows.Push(window);
            Time.timeScale = 0f;
        }

        public void CloseTop()
        {
            if (_windows.Count == 0) return;

            _windows.Pop().SetActive(false);

            if (_windows.Count == 0) Time.timeScale = 1f;
        }
    }
}
