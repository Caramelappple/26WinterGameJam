using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace UI
{
    public sealed class TimerText : MonoBehaviour
    {
        private const int WarningTime = 10;

        [Header("연결")]
        [SerializeField] private TMP_Text label;

        [Header("시간")]
        [Tooltip("0이면 올라가는 타이머, 0보다 크면 카운트다운")]
        [SerializeField] private float duration;
        [SerializeField] private UnityEvent onTimeOver;

        private float _elapsed;
        private int _shown = -1;

        public float Elapsed => _elapsed;

        private void Update()
        {
            _elapsed += Time.deltaTime;

            if (duration <= 0f)
            {
                Show(Mathf.FloorToInt(_elapsed));
                return;
            }

            float remain = Mathf.Max(0f, duration - _elapsed);
            Show(Mathf.CeilToInt(remain));

            if (remain > 0f) return;

            enabled = false;
            onTimeOver.Invoke();
        }

        public void Restart()
        {
            _elapsed = 0f;
            _shown = -1;
            enabled = true;
        }

        private void Show(int seconds)
        {
            if (seconds == _shown) return;

            _shown = seconds;
            label.text = $"{seconds / 60:00}:{seconds % 60:00}";

            if (duration <= 0f || seconds > WarningTime) return;

            label.transform.DOKill(true);
            label.transform.DOPunchScale(Vector3.one * 0.25f, 0.25f).SetLink(gameObject);
        }
    }
}
