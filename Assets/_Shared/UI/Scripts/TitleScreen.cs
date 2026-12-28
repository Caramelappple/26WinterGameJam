using DevLib.EventChannel;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    public sealed class TitleScreen : MonoBehaviour
    {
        [Header("씬")]
        [SerializeField] private StringEventChannelSO loadChannel;
        [SerializeField] private string gameScene;

        [Header("패널")]
        [SerializeField] private UIManager manager;
        [SerializeField] private UIPanel settingsPanel;
        [SerializeField] private UIPanel creditsPanel;

        [Header("버튼")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button quitButton;

        private void OnEnable()
        {
            startButton.onClick.AddListener(HandleStart);
            settingsButton.onClick.AddListener(HandleSettings);
            creditsButton.onClick.AddListener(HandleCredits);
            quitButton.onClick.AddListener(HandleQuit);
            settingsPanel.OnClosed += HandlePanelClosed;
            creditsPanel.OnClosed += HandlePanelClosed;
        }

        private void OnDisable()
        {
            startButton.onClick.RemoveListener(HandleStart);
            settingsButton.onClick.RemoveListener(HandleSettings);
            creditsButton.onClick.RemoveListener(HandleCredits);
            quitButton.onClick.RemoveListener(HandleQuit);
            settingsPanel.OnClosed -= HandlePanelClosed;
            creditsPanel.OnClosed -= HandlePanelClosed;
        }

        private void Start()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer)
                quitButton.gameObject.SetActive(false);

            EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }

        private void HandleStart() => loadChannel.Raise(gameScene);

        private void HandleSettings() => OpenPanel(settingsPanel);

        private void HandleCredits() => OpenPanel(creditsPanel);

        private void HandleQuit()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void HandlePanelClosed() => SetButtons(true);

        private void OpenPanel(UIPanel panel)
        {
            manager.Open(panel);
            SetButtons(false);
        }

        private void SetButtons(bool interactable)
        {
            startButton.interactable = interactable;
            settingsButton.interactable = interactable;
            creditsButton.interactable = interactable;
            quitButton.interactable = interactable;
        }
    }
}
