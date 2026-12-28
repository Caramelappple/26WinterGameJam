using DevLib.EventChannel;
using DG.Tweening;
using Febucci.UI;
using UnityEngine;

namespace UI
{
    public sealed class TutorialHint : MonoBehaviour
    {
        private const float FadeTime = 0.25f;

        [Header("채널")]
        [SerializeField] private StringEventChannelSO showChannel;
        [SerializeField] private EventChannelSO hideChannel;

        [Header("연결")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TextAnimator_TMP label;

        private void OnEnable()
        {
            showChannel.OnRaised += Show;
            hideChannel.OnRaised += Hide;
        }

        private void OnDisable()
        {
            showChannel.OnRaised -= Show;
            hideChannel.OnRaised -= Hide;
        }

        public void Show(string message)
        {
            label.SetText(message);
            Fade(1f);
        }

        public void Hide() => Fade(0f);

        private void Fade(float alpha)
        {
            canvasGroup.DOKill();
            canvasGroup.DOFade(alpha, FadeTime).SetUpdate(true).SetLink(gameObject);
        }
    }
}
