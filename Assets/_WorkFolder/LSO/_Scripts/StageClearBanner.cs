using DG.Tweening;
using TMPro;
using UnityEngine;

public sealed class StageClearBanner : MonoBehaviour
{
    private const float FadeTime = 0.25f;
    //사라진 뒤에 섬이 넓어지도록 RaidSystem의 대기 시간 안에 끝낸다
    private const float StayTime = 2f;

    [Header("연결")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text label;

    public void Show(int stage)
    {
        label.text = $"STAGE {stage} CLEAR";

        DOTween.Sequence()
            .Append(canvasGroup.DOFade(1f, FadeTime))
            .AppendInterval(StayTime)
            .Append(canvasGroup.DOFade(0f, FadeTime))
            .SetLink(gameObject);
    }
}
