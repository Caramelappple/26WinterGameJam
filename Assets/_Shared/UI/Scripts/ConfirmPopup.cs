using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class ConfirmPopup : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private UIManager manager;
        [SerializeField] private UIPanel panel;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        private Action _onYes;
        private Action _onNo;

        private void OnEnable()
        {
            yesButton.onClick.AddListener(HandleYes);
            noButton.onClick.AddListener(manager.CloseTop);
            panel.OnClosed += HandleClosed;
        }

        private void OnDisable()
        {
            yesButton.onClick.RemoveListener(HandleYes);
            noButton.onClick.RemoveListener(manager.CloseTop);
            panel.OnClosed -= HandleClosed;
        }

        public void Show(string message, Action onYes, Action onNo = null)
        {
            messageText.text = message;
            _onYes = onYes;
            _onNo = onNo;
            manager.Open(panel);
        }

        private void HandleYes()
        {
            Action confirm = _onYes;
            _onNo = null;
            manager.Close(panel);
            confirm?.Invoke();
        }

        private void HandleClosed() => _onNo?.Invoke();
    }
}
