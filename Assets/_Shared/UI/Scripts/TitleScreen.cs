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
        private const float EmptySaveAlpha = 0.35f;

        [Header("씬")]
        [SerializeField] private StringEventChannelSO loadChannel;
        [SerializeField] private string gameScene;
        [Tooltip("새 게임일 때만 거쳐 가는 씬. 비우면 바로 게임 씬을 부른다")]
        [SerializeField] private string introScene;

        [Header("패널")]
        [SerializeField] private UIManager manager;
        [SerializeField] private UIPanel settingsPanel;
        [SerializeField] private UIPanel creditsPanel;
        [SerializeField] private ConfirmPopup confirmPopup;

        [Header("버튼")]
        [SerializeField] private Button continueButton;
        [SerializeField] private CanvasGroup continueGroup;
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button resetButton;

        private void OnEnable()
        {
            continueButton.onClick.AddListener(HandleContinue);
            startButton.onClick.AddListener(HandleStart);
            settingsButton.onClick.AddListener(HandleSettings);
            creditsButton.onClick.AddListener(HandleCredits);
            quitButton.onClick.AddListener(HandleQuit);
            resetButton.onClick.AddListener(HandleReset);
            settingsPanel.OnClosed += HandlePanelClosed;
            creditsPanel.OnClosed += HandlePanelClosed;
        }

        private void OnDisable()
        {
            continueButton.onClick.RemoveListener(HandleContinue);
            startButton.onClick.RemoveListener(HandleStart);
            settingsButton.onClick.RemoveListener(HandleSettings);
            creditsButton.onClick.RemoveListener(HandleCredits);
            quitButton.onClick.RemoveListener(HandleQuit);
            resetButton.onClick.RemoveListener(HandleReset);
            settingsPanel.OnClosed -= HandlePanelClosed;
            creditsPanel.OnClosed -= HandlePanelClosed;
        }

        private void Start()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer)
                quitButton.gameObject.SetActive(false);

            RefreshContinue();
        }

        private void RefreshContinue()
        {
            bool hasSave = SaveStorage.Exists;
            continueButton.interactable = hasSave;
            //버튼 색 전환은 글자와 아이콘을 못 바꿔서 통째로 흐리게 한다
            continueGroup.alpha = hasSave ? 1f : EmptySaveAlpha;
            Button first = hasSave ? continueButton : startButton;
            EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        private void HandleReset()
        {
            SetButtons(false);
            confirmPopup.Show("모든 데이터를 지울까요?", ResetData, HandlePanelClosed);
        }

        private void ResetData()
        {
            SaveStorage.ResetAll();
            SetButtons(true);
            RefreshContinue();
        }

        private void HandleContinue() => loadChannel.Raise(gameScene);

        private void HandleStart()
        {
            if (!SaveStorage.Exists)
            {
                StartNew();
                return;
            }

            SetButtons(false);
            confirmPopup.Show("저장을 지울까요?", StartNew, HandlePanelClosed);
        }

        private void StartNew()
        {
            SaveStorage.Delete();
            loadChannel.Raise(string.IsNullOrEmpty(introScene) ? gameScene : introScene);
        }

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
            continueButton.interactable = interactable && SaveStorage.Exists;
            startButton.interactable = interactable;
            settingsButton.interactable = interactable;
            creditsButton.interactable = interactable;
            quitButton.interactable = interactable;
            resetButton.interactable = interactable;
        }
    }
}
