using System;
using DG.Tweening;
using UnityEngine;

public sealed class Bomb : MonoBehaviour
{
    [SerializeField] private GameObject model;
    [SerializeField] private ParticleSystem explosion;
    [SerializeField] private float fallTime = 0.5f;

    public void Drop(Vector3 landing, Action onLanded)
    {
        DOTween.Sequence()
            .Append(transform.DOMove(landing, fallTime).SetEase(Ease.InQuad))
            .AppendCallback(() =>
            {
                model.SetActive(false);
                // 폭탄은 바로 사라지므로 이펙트는 자식으로 두지 않는다
                Instantiate(explosion, landing, Quaternion.identity, transform.parent);
                Sfx.Play(SfxId.BombExplosion);
                onLanded();
            })
            .SetLink(gameObject)
            .OnComplete(() => Destroy(gameObject));
    }
}
