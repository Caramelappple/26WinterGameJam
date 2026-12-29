using System;
using DG.Tweening;
using UnityEngine;

public sealed class Balloon : Enemy
{
    private const float DescendTime = 0.7f;
    private const float BobHeight = 0.12f;
    private const float BobSpeed = 1.8f;
    private const float OverDistance = 1f;
    private const float ShadowHeight = 0.08f;
    private const float HighShadow = 0.25f;
    private const float LowShadow = 0.55f;
    private const float CrashTime = 1.1f;
    private const float LowFlame = 0.45f;
    private const float FlameTime = 0.4f;

    [Header("연결")]
    [SerializeField] private Transform model;
    [SerializeField] private GameObject flame;
    [SerializeField] private ParticleSystem smoke;
    [SerializeField] private SpriteRenderer shadow;
    [SerializeField] private Bomb bombPrefab;

    [Header("폭탄")]
    [Tooltip("등대 바닥에서 폭탄이 터지는 곳까지의 높이")]
    [SerializeField] private float roofHeight = 2f;

    private BalloonSO _source;
    private Lighthouse _lighthouse;
    private Island _island;
    //등대 위에서 멈출 자리. 높이는 무시
    private Vector3 _stop;
    private Vector3 _enterFrom;
    private Vector3 _enterTo;
    private float _enterTime;
    private bool _isHigh = true;
    private bool _isArrived;
    private float _cooldown;
    private int _bombs;

    public event Action OnBombed;

    public override int Bounty => _source.Bounty;
    public override bool IsAir => true;
    public override bool IsHigh => _isHigh;
    public override float HitChance => _isHigh ? _source.HighHitChance : 1f;
    public override bool IsTargetable => base.IsTargetable && !IsEntering;
    //떨어지던 폭탄까지 터져야 끝
    public override bool IsCleared => base.IsCleared && _bombs == 0;

    private bool IsEntering => _enterTime < _source.EnterTime;
    private bool IsOverLighthouse => GetDistance(_lighthouse.transform.position) < OverDistance;

    public void Fly(BalloonSO source, Lighthouse lighthouse, Island island, Vector3 stop, Vector3 from)
    {
        _source = source;
        _lighthouse = lighthouse;
        _island = island;
        _stop = stop;
        _enterFrom = from;
        _enterTo = transform.position;
        _enterTo.y = GetHeight(GetDescent(GetDistance(stop)));
        _cooldown = source.FirstDelay;

        Health.SetMaxHealth(source.Health);
        Health.Revive();

        Vector3 heading = stop - transform.position;
        heading.y = 0f;
        transform.rotation = Quaternion.LookRotation(heading);
        Enter();
    }

    private void Update()
    {
        if (IsEntering)
        {
            _enterTime += Time.deltaTime;
            Enter();
        }
        else
        {
            Move();
        }

        model.localPosition = Vector3.up * (Mathf.Sin(Time.time * BobSpeed) * BobHeight);
        if (!_isArrived) return;

        _cooldown -= Time.deltaTime;
        if (_cooldown > 0f) return;

        _cooldown = _source.DropInterval;
        DropBomb(_source.Damage);
    }

    private void Enter()
    {
        float ratio = DOVirtual.EasedValue(0f, 1f, Mathf.Clamp01(_enterTime / _source.EnterTime), Ease.OutQuad);

        transform.position = Vector3.Lerp(_enterFrom, _enterTo, ratio);
        PlaceShadow(Mathf.Lerp(0f, HighShadow, ratio));
    }

    private void Move()
    {
        Vector3 position = transform.position;
        _stop.y = position.y;
        float speed = _isHigh ? _source.HighSpeed : _source.LowSpeed;
        position = Vector3.MoveTowards(position, _stop, speed * Time.deltaTime);

        float distance = Vector3.Distance(position, _stop);
        _isArrived = distance <= 0f;
        if (_isHigh && distance <= _source.DescendDistance)
            Descend();

        float ratio = GetDescent(distance);
        position.y = GetHeight(ratio);
        transform.position = position;
        PlaceShadow(Mathf.Lerp(HighShadow, LowShadow, ratio));
    }

    //멈추기 전에 다 내려오게
    private float GetDescent(float distance) => (1f - distance / _source.DescendDistance) / DescendTime;

    private float GetHeight(float ratio)
        => _island.WaterHeight + Mathf.SmoothStep(_source.HighHeight, _source.LowHeight, ratio);

    private void Descend()
    {
        _isHigh = false;
        flame.transform.DOScale(flame.transform.localScale * LowFlame, FlameTime).SetLink(flame);
        smoke.Play();
    }

    private void PlaceShadow(float alpha)
    {
        Vector3 position = transform.position;
        position.y = _island.GetSurface(position) + ShadowHeight;
        shadow.transform.position = position;
        shadow.color = new Color(0f, 0f, 0f, alpha);
    }

    //등대 위가 아니면 연출만
    private void DropBomb(float damage)
    {
        bool isOver = IsOverLighthouse;
        Vector3 landing = transform.position;
        if (isOver)
            landing = _lighthouse.transform.position + Vector3.up * roofHeight;
        else
            landing.y = _island.GetSurface(landing);

        _bombs++;
        Bomb bomb = Instantiate(bombPrefab, transform.position, Quaternion.identity, transform.parent);
        bomb.Drop(landing, () =>
        {
            _bombs--;
            if (!this || !isOver) return;

            OnBombed?.Invoke();
            _lighthouse.Health.TakeDamage(damage);
        });
    }

    protected override void Die()
    {
        DropBomb(_source.LastDamage);
        flame.SetActive(false);
        shadow.enabled = false;

        DOTween.Sequence()
            .Append(transform.DOMoveY(_island.GetSurface(transform.position), CrashTime).SetEase(Ease.InQuad))
            .Join(model.DOLocalRotate(new Vector3(25f, 540f, 0f), CrashTime, RotateMode.FastBeyond360))
            .Join(model.DOScale(new Vector3(0.3f, 0.5f, 0.3f), CrashTime))
            .SetLink(gameObject)
            .OnComplete(() => gameObject.SetActive(false));
    }

    private float GetDistance(Vector3 target)
    {
        target.y = transform.position.y;
        return Vector3.Distance(transform.position, target);
    }
}
