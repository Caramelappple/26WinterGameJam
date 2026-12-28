using DevLib.ServiceLocator;
using DevLib.SoundSystem.Runtime;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    [RequireComponent(typeof(Button))]
    public sealed class ButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        private const float ScaleTime = 0.1f;

        [Header("크기")]
        [SerializeField] private float hoverScale = 1.08f;

        [Header("소리")]
        [SerializeField] private SoundClipSO hoverClip;
        [SerializeField] private SoundClipSO clickClip;

        private Button _button;

        private void Awake() => _button = GetComponent<Button>();

        private void OnEnable() => _button.onClick.AddListener(HandleClick);

        private void OnDisable()
        {
            _button.onClick.RemoveListener(HandleClick);
            transform.DOKill();
            transform.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_button.IsInteractable()) return;

            EventSystem.current.SetSelectedGameObject(gameObject);
            Play(hoverClip);
        }

        public void OnSelect(BaseEventData eventData)
        {
            Grow(hoverScale);

            if (eventData is AxisEventData)
                Play(hoverClip);
        }

        public void OnDeselect(BaseEventData eventData) => Grow(1f);

        private void HandleClick() => Play(clickClip);

        private void Grow(float scale)
        {
            transform.DOKill();
            transform.DOScale(scale, ScaleTime).SetUpdate(true).SetLink(gameObject);
        }

        private static void Play(SoundClipSO clip) => ServiceLocator.Get<IAudioService>().PlaySfx(clip);
    }
}
