using System.Collections;
using DG.Tweening;
using UnityEngine;

public sealed class RaidArrow : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private RaidSystem raidSystem;

    [Header("화살표")]
    [SerializeField] private SpriteRenderer arrowPrefab;
    [Tooltip("배가 멈추는 지점에서 이만큼 더 먼 바다에 둔다")]
    [SerializeField] private float offset = 0.8f;
    [SerializeField] private float height = 0.05f;
    [SerializeField] private float swing = 0.3f;
    [SerializeField] private float swingTime = 0.6f;

    [Header("열기구 화살표")]
    [SerializeField] private Color balloonColor = new(1f, 0.6f, 0.2f, 0.9f);
    [Tooltip("해안에서 이만큼 먼 바다에 둔다")]
    [SerializeField] private float balloonOffset = 3.4f;

    private readonly Transform[] _pivots = new Transform[4];
    private Transform _balloonPivot;

    private void Awake()
    {
        for (int i = 0; i < _pivots.Length; i++)
            _pivots[i] = CreateArrow(arrowPrefab.color);

        _balloonPivot = CreateArrow(balloonColor);
    }

    private Transform CreateArrow(Color color)
    {
        Transform pivot = new GameObject("Raid Arrow Pivot").transform;
        pivot.SetParent(transform);
        pivot.gameObject.SetActive(false);

        SpriteRenderer arrow = Instantiate(arrowPrefab, pivot);
        arrow.color = color;
        arrow.transform.DOLocalMoveZ(swing, swingTime)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(arrow.gameObject);

        return pivot;
    }

    private void OnEnable() => raidSystem.OnChanged += Refresh;

    private void OnDisable() => raidSystem.OnChanged -= Refresh;

    //등대가 Start에서 자리를 잡으므로 한 프레임 뒤에 놓는다
    private IEnumerator Start()
    {
        yield return null;
        Refresh();
    }

    private void Refresh()
    {
        bool isReady = raidSystem.IsReady;

        for (int i = 0; i < _pivots.Length; i++)
        {
            bool isShown = isReady && i < raidSystem.NextDirections.Count;
            _pivots[i].gameObject.SetActive(isShown);
            if (!isShown) continue;

            Vector3 direction = RaidSystem.GetHeading((int)raidSystem.NextDirections[i] * 90f);
            Vector3 position = raidSystem.GetAnchor(direction, raidSystem.NextRaid.Ship)
                + direction * offset + Vector3.up * height;
            _pivots[i].SetPositionAndRotation(position, Quaternion.LookRotation(direction));
        }

        RefreshBalloon(isReady && raidSystem.NextRaid.HasAir);
    }

    private void RefreshBalloon(bool isShown)
    {
        _balloonPivot.gameObject.SetActive(isShown);
        if (!isShown) return;

        Vector3 direction = RaidSystem.GetHeading((int)raidSystem.BalloonDirection * 90f);
        Vector3 position = raidSystem.GetCoast(direction) + direction * balloonOffset + Vector3.up * height;
        _balloonPivot.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
    }
}
