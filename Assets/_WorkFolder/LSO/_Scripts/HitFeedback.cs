using System.Collections.Generic;
using CombatSystem;
using DG.Tweening;
using UnityEngine;

// 맞으면 시간이 잠깐 멈추고 화면이 흔들리며, 번쩍이고 움찔하고 파편이 튄다
[RequireComponent(typeof(HealthComponent))]
public sealed class HitFeedback : MonoBehaviour
{
    private const float FlashTime = 0.08f;
    // 집중 사격을 받아도 원래 색이 보이게 쉬는 시간
    private const float FlashRest = 0.08f;
    private const float PunchTime = 0.25f;

    [Header("연결")]
    [SerializeField] private Transform model;
    [SerializeField] private ParticleSystem sparks;
    [SerializeField] private Material flashMaterial;

    [Header("연출")]
    [Tooltip("원래 크기에 대한 비율. 옆으로 퍼지고 위아래로 눌린다")]
    [SerializeField] private float squash = 0.09f;
    [SerializeField] private int sparkCount = 8;
    [SerializeField] private float shake = 0.04f;

    private readonly List<Renderer> _parts = new();
    private readonly List<Material[]> _originals = new();
    private HealthComponent _health;
    private Vector3 _scale;
    private Tween _punch;
    private float _flashLeft;
    private float _restLeft;
    private float _damage;
    private CameraRig _rig;

    private void Awake()
    {
        _health = GetComponent<HealthComponent>();
        _scale = model.localScale;
    }

    private void OnEnable() => _health.OnDamaged += HandleDamaged;

    private void OnDisable()
    {
        _health.OnDamaged -= HandleDamaged;
        _damage = 0f;
        Restore();
    }

    private void HandleDamaged(float damage)
    {
        if (TryGetComponent(out Lighthouse _))
            Sfx.Play(SfxId.LighthouseHit);
        else if (_health.IsAlive)
            Sfx.Play(SfxId.EnemyHit);

        _damage += damage;

        // 이어지는 침몰·추락 연출이 원래 크기에서 시작하게 먼저 끝낸다
        if (!_health.IsAlive)
            _punch?.Complete();
    }

    // 같은 프레임에 나눠 들어온 피해는 한 번에 보여준다
    private void LateUpdate()
    {
        // 패배 화면에서 시간이 멈춰도 색은 돌아와야 한다
        if (_flashLeft > 0f)
        {
            _flashLeft -= Time.unscaledDeltaTime;
            if (_flashLeft <= 0f) Restore();
        }
        else
        {
            _restLeft -= Time.unscaledDeltaTime;
        }

        if (_damage <= 0f) return;

        _damage = 0f;
        Flash();
        Punch();
        sparks.Emit(sparkCount);
        Shake();
        HitStop.Play();
    }

    private void Flash()
    {
        if (_originals.Count > 0 || _restLeft > 0f) return;

        _flashLeft = FlashTime;

        if (_parts.Count == 0)
        {
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
            {
                if (part is MeshRenderer or SkinnedMeshRenderer)
                    _parts.Add(part);
            }
        }

        foreach (Renderer part in _parts)
        {
            Material[] original = part.sharedMaterials;
            _originals.Add(original);

            Material[] flash = new Material[original.Length];
            for (int i = 0; i < flash.Length; i++)
                flash[i] = flashMaterial;
            part.sharedMaterials = flash;
        }
    }

    private void Restore()
    {
        for (int i = 0; i < _originals.Count; i++)
        {
            if (_parts[i]) _parts[i].sharedMaterials = _originals[i];
        }

        _originals.Clear();
        _flashLeft = 0f;
        _restLeft = FlashRest;
    }

    private void Punch()
    {
        _punch?.Complete();

        // 등장 중이거나 죽은 뒤에는 크기를 다른 연출이 쓴다
        if (!_health.IsAlive || DOTween.IsTweening(model)) return;

        Vector3 punch = Vector3.Scale(_scale, new Vector3(squash, -squash, squash));
        _punch = model.DOPunchScale(punch, PunchTime, 8, 0.8f).SetLink(model.gameObject);
    }

    private void Shake()
    {
        if (!_rig) _rig = Camera.main.GetComponentInParent<CameraRig>();

        _rig.Shake(shake);
    }
}
