using System.Collections.Generic;
using DevLib.EventChannel;
using DG.Tweening;
using Febucci.UI;
using UnityEngine;

namespace UI
{
    public sealed class ToastView : MonoBehaviour
    {
        private const float FadeTime = 0.25f;

        [Header("연결")]
        [SerializeField] private StringEventChannelSO channel;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TextAnimator_TMP label;

        [Header("시간")]
        [SerializeField] private float stayTime = 1.5f;

        private readonly Queue<string> _messages = new();
        private bool _isShowing;

        private void OnEnable() => channel.OnRaised += Show;

        private void OnDisable() => channel.OnRaised -= Show;

        public void Show(string message)
        {
            _messages.Enqueue(message);

            if (_isShowing) return;

            PlayNext();
        }

        private void PlayNext()
        {
            _isShowing = _messages.Count > 0;

            if (!_isShowing) return;

            label.SetText(_messages.Dequeue());

            DOTween.Sequence()
                .Append(canvasGroup.DOFade(1f, FadeTime))
                .AppendInterval(stayTime)
                .Append(canvasGroup.DOFade(0f, FadeTime))
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(PlayNext);
        }
    }
}
