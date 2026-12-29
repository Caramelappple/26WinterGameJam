using System;
using DG.Tweening;
using UnityEngine;

public sealed class Bomb : MonoBehaviour
{
    [SerializeField] private GameObject model;
    [SerializeField] private Transform blast;
    [SerializeField] private float fallTime = 0.5f;
    [SerializeField] private float blastSize = 1.4f;
    [SerializeField] private float blastTime = 0.2f;

    public void Drop(Vector3 landing, Action onLanded)
    {
        blast.localScale = Vector3.zero;
        DOTween.Sequence()
            .Append(transform.DOMove(landing, fallTime).SetEase(Ease.InQuad))
            .AppendCallback(() =>
            {
                model.SetActive(false);
                onLanded();
            })
            .Append(blast.DOScale(blastSize, blastTime).SetEase(Ease.OutQuad))
            .Append(blast.DOScale(0f, blastTime))
            .SetLink(gameObject)
            .OnComplete(() => Destroy(gameObject));
    }
}
