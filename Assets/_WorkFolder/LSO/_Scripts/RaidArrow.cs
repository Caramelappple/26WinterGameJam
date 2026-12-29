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

    private Transform _pivot;

    private void Awake()
    {
        _pivot = new GameObject("Raid Arrow Pivot").transform;
        _pivot.SetParent(transform);
        _pivot.gameObject.SetActive(false);

        Transform arrow = Instantiate(arrowPrefab, _pivot).transform;
        arrow.DOLocalMoveZ(swing, swingTime)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(arrow.gameObject);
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
        bool isReady = !raidSystem.IsBattle && !raidSystem.IsWon && !raidSystem.IsLost;
        _pivot.gameObject.SetActive(isReady);
        if (!isReady) return;

        Vector3 direction = RaidSystem.GetHeading((int)raidSystem.NextRaid.Direction * 90f);
        Vector3 position = raidSystem.GetAnchor(direction) + direction * offset + Vector3.up * height;
        _pivot.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
    }
}
