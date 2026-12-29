using System.Collections.Generic;
using DevLib.InputSO;
using UnityEngine;

namespace UI
{
    public sealed class UIManager : MonoBehaviour
    {
        [Header("입력")]
        [SerializeField] private UIInputSO input;

        [Header("일시정지")]
        [SerializeField] private bool canPause;
        [SerializeField] private UIPanel pausePanel;

        private readonly List<UIPanel> _panels = new();
        private Canvas _canvas;
        private UnityEngine.UI.GraphicRaycaster _raycaster;
        private float _gameSpeed = 1f;

        public bool IsOpen => _panels.Count > 0;
        public bool IsHudHidden { get; private set; }

        private void Awake()
        {
            TryGetComponent(out _canvas);
            TryGetComponent(out _raycaster);
        }

        private void OnEnable() => input.OnKeyPressCancel += HandleCancel;

        private void OnDisable()
        {
            input.OnKeyPressCancel -= HandleCancel;
            Time.timeScale = 1f;
        }

        public bool IsTop(UIPanel panel) => IsOpen && _panels[^1] == panel;

        public void SetHudHidden(bool isHidden)
        {
            IsHudHidden = isHidden;
            RefreshHudVisibility();
        }

        public void SetGameSpeed(float speed)
        {
            _gameSpeed = speed;
            RefreshTimeScale();
        }

        public void Open(UIPanel panel)
        {
            if (_panels.Contains(panel)) return;

            _panels.Add(panel);
            panel.Open();
            Refresh();
        }

        public void Close(UIPanel panel)
        {
            if (!_panels.Remove(panel)) return;

            panel.Close();
            Refresh();
        }

        public void CloseTop()
        {
            if (_panels.Count == 0) return;

            Close(_panels[^1]);
        }

        private void HandleCancel()
        {
            if (_panels.Count > 0 && _panels[^1].Closable)
            {
                CloseTop();
                return;
            }

            if (!canPause) return;
            if (_panels.Count > 0 && !_panels[^1].CanPause) return;

            Open(pausePanel);
        }

        private void Refresh()
        {
            for (int i = 0; i < _panels.Count; i++)
                _panels[i].SetInteractable(i == _panels.Count - 1);

            RefreshTimeScale();
            if (IsHudHidden)
                RefreshHudVisibility();
        }

        private void RefreshTimeScale() => Time.timeScale = _panels.Exists(panel => panel.PausesGame) ? 0f : _gameSpeed;

        private void RefreshHudVisibility()
        {
            // 감상 모드에서도 일시정지와 결과창을 사용할 수 있다
            bool isVisible = !IsHudHidden || IsOpen;
            if (_canvas) _canvas.enabled = isVisible;
            if (_raycaster) _raycaster.enabled = isVisible;
        }
    }
}
