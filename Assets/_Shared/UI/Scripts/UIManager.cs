using System;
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

        public bool IsOpen => _panels.Count > 0;

        // 열린 패널이 없을 때 게임 쪽에서 취소 입력을 먼저 쓰면 true를 돌려준다
        public Func<bool> CancelInterceptor { get; set; }

        private void OnEnable() => input.OnKeyPressCancel += HandleCancel;

        private void OnDisable()
        {
            input.OnKeyPressCancel -= HandleCancel;
            Time.timeScale = 1f;
        }

        public bool IsTop(UIPanel panel) => IsOpen && _panels[^1] == panel;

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

            if (_panels.Count == 0 && CancelInterceptor != null && CancelInterceptor()) return;
            if (!canPause) return;
            if (_panels.Count > 0 && !_panels[^1].CanPause) return;

            Open(pausePanel);
        }

        private void Refresh()
        {
            for (int i = 0; i < _panels.Count; i++)
                _panels[i].SetInteractable(i == _panels.Count - 1);

            Time.timeScale = _panels.Exists(panel => panel.PausesGame) ? 0f : 1f;
        }
    }
}
