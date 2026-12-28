using DevLib.EventChannel;
using Febucci.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class ResultScreen : MonoBehaviour
    {
        private const string BestKey = "BestScore";

        [Header("채널")]
        [SerializeField] private IntEventChannelSO clearChannel;
        [SerializeField] private IntEventChannelSO failChannel;
        [SerializeField] private StringEventChannelSO loadChannel;
        [SerializeField] private string titleScene;

        [Header("연결")]
        [SerializeField] private UIManager manager;
        [SerializeField] private UIPanel panel;
        [SerializeField] private TextAnimator_TMP headline;
        [SerializeField] private NumberText scoreText;
        [SerializeField] private TMP_Text bestText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button titleButton;

        private void OnEnable()
        {
            clearChannel.OnRaised += HandleClear;
            failChannel.OnRaised += HandleFail;
            restartButton.onClick.AddListener(HandleRestart);
            titleButton.onClick.AddListener(HandleTitle);
        }

        private void OnDisable()
        {
            clearChannel.OnRaised -= HandleClear;
            failChannel.OnRaised -= HandleFail;
            restartButton.onClick.RemoveListener(HandleRestart);
            titleButton.onClick.RemoveListener(HandleTitle);
        }

        private void HandleClear(int score) => Show("<wave>클리어!</wave>", score);

        private void HandleFail(int score) => Show("<shake>게임 오버</shake>", score);

        private void Show(string message, int score)
        {
            int best = Mathf.Max(PlayerPrefs.GetInt(BestKey), score);
            PlayerPrefs.SetInt(BestKey, best);
            PlayerPrefs.Save();

            manager.Open(panel);
            headline.SetText(message);
            scoreText.Set(score);
            bestText.text = $"최고 점수 {best:N0}";
        }

        private void HandleRestart() => loadChannel.Raise(gameObject.scene.name);

        private void HandleTitle() => loadChannel.Raise(titleScene);
    }
}
