using System;
using DG.Tweening;
using UnityEngine;

public sealed class Airship : Enemy
{
    private const float AppearTime = 1f;
    private const float BobHeight = 0.1f;
    private const float BobSpeed = 1.2f;
    private const float ShadowHeight = 0.08f;
    private const float ShadowAlpha = 0.4f;
    private const float SwellSize = 1.2f;
    private const float SwellTime = 0.4f;
    private const float BlastTime = 0.25f;

    [Header("연결")]
    [SerializeField] private Transform model;
    [SerializeField] private Transform propeller;
    [SerializeField] private Transform blast;
    [SerializeField] private SpriteRenderer shadow;

    [Header("프로펠러")]
    [Tooltip("1초에 도는 각도")]
    [SerializeField] private float propellerSpeed = 540f;

    [Header("폭발")]
    [SerializeField] private float blastSize = 3f;

    private Island _island;
    private Vector3 _stop;
    private bool _isArrived;
    private bool _isReleased;

    public event Action<Airship> OnBurst;

    public AirshipSO Source { get; private set; }
    public override int Bounty => _isArrived ? 0 : Source.Bounty;
    public override bool IsAir => true;
    public override bool IsCleared => base.IsCleared && _isReleased;

    public void Fly(AirshipSO source, Island island, Vector3 lighthouse)
    {
        Source = source;
        _island = island;
        _stop = lighthouse;
        _stop.y = island.WaterHeight + source.Height;

        Vector3 position = transform.position;
        position.y = _stop.y;
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(_stop - position));

        Health.SetMaxHealth(source.Health);
        Health.Revive();
        blast.localScale = Vector3.zero;
        model.DOScale(0f, AppearTime).From().SetEase(Ease.OutQuad).SetLink(gameObject);
        PlaceShadow();
    }

    private void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, _stop, Source.Speed * Time.deltaTime);
        model.localPosition = Vector3.up * (Mathf.Sin(Time.time * BobSpeed) * BobHeight);
        propeller.Rotate(0f, propellerSpeed * Time.deltaTime, 0f);
        PlaceShadow();
        if (transform.position != _stop) return;

        _isArrived = true;
        Health.TakeDamage(Health.CurrentHealth);
    }

    private void PlaceShadow()
    {
        Vector3 position = transform.position;
        position.y = _island.GetSurface(position) + ShadowHeight;
        shadow.transform.position = position;
        shadow.color = new Color(0f, 0f, 0f, ShadowAlpha);
    }

    protected override void Die()
    {
        model.DOKill();
        DOTween.Sequence()
            .Append(model.DOScale(SwellSize, SwellTime).SetEase(Ease.InBack))
            .Join(model.DOShakeRotation(SwellTime, 8f, 30))
            .AppendCallback(Release)
            .Append(blast.DOScale(blastSize, BlastTime).SetEase(Ease.OutQuad))
            .Append(blast.DOScale(0f, BlastTime))
            .SetLink(gameObject)
            .OnComplete(() => gameObject.SetActive(false));
    }

    private void Release()
    {
        model.gameObject.SetActive(false);
        shadow.enabled = false;
        OnBurst?.Invoke(this);
        _isReleased = true;
    }
}
