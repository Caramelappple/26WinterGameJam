using Cysharp.Threading.Tasks;
using DevLib.EventChannel;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DevLib.SceneSystem
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class SceneLoader : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private StringEventChannelSO loadChannel;
        [SerializeField] private string firstScene;

        [Header("페이드")]
        [SerializeField] private float fadeTime = 0.5f;

        private CanvasGroup _canvasGroup;
        private string _currentScene;
        private bool _isLoading;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _canvasGroup.alpha = 1f;
        }

        private void OnEnable() => loadChannel.OnRaised += HandleLoad;

        private void OnDisable() => loadChannel.OnRaised -= HandleLoad;

        private void Start()
        {
            Scene opened = SceneManager.GetSceneByName(firstScene);

            if (opened.isLoaded)
            {
                _currentScene = firstScene;
                SceneManager.SetActiveScene(opened);
                _canvasGroup.alpha = 0f;
                _canvasGroup.blocksRaycasts = false;
                return;
            }

            HandleLoad(firstScene);
        }

        private void HandleLoad(string sceneName)
        {
            if (_isLoading) return;

            Load(sceneName).Forget();
        }

        private async UniTaskVoid Load(string sceneName)
        {
            _isLoading = true;
            _canvasGroup.blocksRaycasts = true;

            await _canvasGroup.DOFade(1f, fadeTime).SetUpdate(true).ToUniTask();

            if (!string.IsNullOrEmpty(_currentScene))
                await SceneManager.UnloadSceneAsync(_currentScene);

            await SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(sceneName));
            _currentScene = sceneName;

            await _canvasGroup.DOFade(0f, fadeTime).SetUpdate(true).ToUniTask();

            _canvasGroup.blocksRaycasts = false;
            _isLoading = false;
        }
    }
}
