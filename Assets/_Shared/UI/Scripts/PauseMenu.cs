using DevLib.EventChannel;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class PauseMenu : MonoBehaviour
    {
        [Header("씬")]
        [SerializeField] private StringEventChannelSO loadChannel;
        [SerializeField] private string titleScene;

        [Header("패널")]
        [SerializeField] private UIManager manager;
        [SerializeField] private UIPanel settingsPanel;
        [SerializeField] private ConfirmPopup confirmPopup;

        [Header("버튼")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button titleButton;

        private void OnEnable()
        {
            resumeButton.onClick.AddListener(manager.CloseTop);
            restartButton.onClick.AddListener(HandleRestart);
            settingsButton.onClick.AddListener(HandleSettings);
            titleButton.onClick.AddListener(HandleTitle);
        }

        private void OnDisable()
        {
            resumeButton.onClick.RemoveListener(manager.CloseTop);
            restartButton.onClick.RemoveListener(HandleRestart);
            settingsButton.onClick.RemoveListener(HandleSettings);
            titleButton.onClick.RemoveListener(HandleTitle);
        }

        private void HandleRestart()
        {
            SaveStorage.Delete();
            loadChannel.Raise(gameObject.scene.name);
        }

        private void HandleSettings() => manager.Open(settingsPanel);

        private void HandleTitle()
            => confirmPopup.Show("타이틀로 돌아갈까요?", () => loadChannel.Raise(titleScene));
    }
}
