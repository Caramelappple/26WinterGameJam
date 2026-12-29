using UnityEngine;

namespace UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class TitleFraming : MonoBehaviour
    {
        [SerializeField] private Camera backgroundCamera;
        [SerializeField] private RectTransform mainLayout;
        [SerializeField] private RectTransform topLeftBorder;
        [SerializeField] private RectTransform bottomLeftBorder;

        private RectTransform _canvas;
        private float _baseCameraSize;
        private Vector2 _topOffset;
        private Vector2 _bottomOffset;
        private Vector2 _lastCanvasSize;
        private Vector2 _lastLayoutSize;

        private void Awake()
        {
            _canvas = GetComponent<RectTransform>();
            _baseCameraSize = backgroundCamera.orthographicSize;
            _topOffset = topLeftBorder.anchoredPosition;
            _bottomOffset = bottomLeftBorder.anchoredPosition;
        }

        private void LateUpdate()
        {
            Vector2 canvasSize = _canvas.rect.size;
            Vector2 layoutSize = mainLayout.rect.size;
            if (layoutSize.y <= 0f || (canvasSize == _lastCanvasSize && layoutSize == _lastLayoutSize)) return;

            _lastCanvasSize = canvasSize;
            _lastLayoutSize = layoutSize;

            // 배경 카메라의 배율을 중앙의 타이틀 레이아웃과 맞춘다.
            backgroundCamera.orthographicSize = _baseCameraSize * (canvasSize.y / layoutSize.y);

            // 문양의 크기는 레이아웃을 따르고 위치는 화면 모서리를 따른다.
            Vector2 padding = (canvasSize - layoutSize) * 0.5f;
            topLeftBorder.anchoredPosition = _topOffset + new Vector2(-padding.x, padding.y);
            bottomLeftBorder.anchoredPosition = _bottomOffset - padding;
        }
    }
}
