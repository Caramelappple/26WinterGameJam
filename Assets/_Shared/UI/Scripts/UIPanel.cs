using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UIPanel : MonoBehaviour
    {
        private const float StartScale = 0.9f;

        [Header("연결")]
        [SerializeField] private RectTransform content;
        [SerializeField] private Selectable firstSelected;

        [Header("동작")]
        [SerializeField] private bool pausesGame = true;
        [SerializeField] private bool closable = true;
        [SerializeField] private bool canPause;
        [SerializeField] private bool showsCursor = true;
        [SerializeField] private float fadeTime = 0.2f;

        private CanvasGroup _canvasGroup;
        private GameObject _previous;

        public event Action OnClosed;

        public bool PausesGame => pausesGame;
        public bool Closable => closable;
        public bool CanPause => canPause;
        public bool ShowsCursor => showsCursor;

        private void Awake() => _canvasGroup = GetComponent<CanvasGroup>();

        public void Open()
        {
            gameObject.SetActive(true);
            _previous = EventSystem.current.currentSelectedGameObject;

            _canvasGroup.DOKill();
            content.DOKill();
            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable = true;
            _canvasGroup.blocksRaycasts = true;
            content.localScale = Vector3.one * StartScale;

            _canvasGroup.DOFade(1f, fadeTime).SetUpdate(true).SetLink(gameObject);
            content.DOScale(1f, fadeTime).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);

            Selectable target = TryGetComponent(out IFirstSelect source) ? source.FirstSelected : firstSelected;
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        public void Close()
        {
            _canvasGroup.DOKill();
            content.DOKill();
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            content.DOScale(StartScale, fadeTime).SetUpdate(true).SetLink(gameObject);
            _canvasGroup.DOFade(0f, fadeTime)
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(() => gameObject.SetActive(false));

            EventSystem.current.SetSelectedGameObject(_previous);
            OnClosed?.Invoke();
        }

        public void SetInteractable(bool interactable) => _canvasGroup.interactable = interactable;
    }
}
