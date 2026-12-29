using DG.Tweening;
using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(RaidSystem))]
public sealed class IslandMusic : MonoBehaviour
{
    [SerializeField] private AudioMixerGroup bgmGroup;
    [SerializeField] private SoundMaster master;

    private const float FadeIn = 6f;
    private const float FadeOut = 8f;
    private const float BattleFade = 0.8f;

    // 음악 간격이 섬 생성이나 명중 판정의 난수에 영향을 주지 않게 한다.
    private readonly System.Random _random = new();
    private RaidSystem _raid;
    private AudioSource _calm;
    private AudioSource _combat;
    private float _calmFade;
    private float _combatFade;
    private bool _inBattle;
    private bool _playingPassage;
    private bool _resume;
    private float _wait;
    private float _fadeAt;

    private void Awake()
    {
        _raid = GetComponent<RaidSystem>();
        _calm = CreateSource(master.exploration.clip, false);
        _combat = CreateSource(master.battle.clip, true);
    }

    private AudioSource CreateSource(AudioClip clip, bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.outputAudioMixerGroup = bgmGroup;
        source.clip = clip;
        source.loop = loop;
        source.volume = 0f;
        source.priority = 32;
        return source;
    }

    private void OnEnable()
    {
        _wait = _random.Next(7, 12);
        _raid.OnChanged += HandleRaid;
        HandleRaid();
    }

    private void OnDisable()
    {
        _raid.OnChanged -= HandleRaid;
        _calm.DOKill();
        _combat.DOKill();
        _calm.Stop();
        _combat.Stop();
        _calmFade = _combatFade = 0f;
        _inBattle = _playingPassage = _resume = false;
    }

    private void HandleRaid()
    {
        // 평상시의 긴 페이드아웃 도중 습격이 시작돼도 빠르게 전환한다.
        if (!_raid.IsReady && _calm.isPlaying)
            EndPassage(BattleFade);

        if (_inBattle == _raid.IsBattle) return;
        _inBattle = _raid.IsBattle;
        _combat.DOKill();
        if (_inBattle)
        {
            _combat.volume = _combatFade = 0f;
            _combat.Play();
            FadeCombat(1f);
        }
        else
        {
            // 결과 창이 시간을 멈춰도 전투곡은 끝까지 줄인다.
            FadeCombat(0f).OnComplete(_combat.Stop);
            _wait = _random.Next(12, 23);
        }
    }

    // 페이드 진행률을 음량과 분리해 재생 중에 볼륨을 바꿔도 전환이 이어지게 한다.
    private Tween FadeCombat(float target) =>
        DOTween.To(() => _combatFade, value => _combatFade = value, target, BattleFade)
            .SetTarget(_combat).SetUpdate(true);

    private Tween FadeCalm(float target, float duration) =>
        DOTween.To(() => _calmFade, value => _calmFade = value, target, duration)
            .SetTarget(_calm).SetEase(Ease.InOutSine).SetUpdate(true);

    private void LateUpdate()
    {
        _calm.volume = _calmFade * master.Volume(master.exploration);
        _combat.volume = _combatFade * master.Volume(master.battle);
    }

    private void Update()
    {
        if (!_raid.IsReady) return;
        if (_playingPassage)
        {
            if (_calm.time >= _fadeAt || !_calm.isPlaying)
                EndPassage(FadeOut);
            return;
        }

        // 일시정지 메뉴를 보고 있는 동안 새 구간을 시작하지 않는다.
        _wait -= Time.deltaTime;
        if (_wait > 0f || Time.timeScale == 0f) return;

        _playingPassage = true;
        _calm.volume = _calmFade = 0f;
        if (_resume) _calm.UnPause();
        else _calm.Play();
        FadeCalm(1f, FadeIn);

        // 곡 끝에 짧은 조각만 남게 될 때는 이번에 끝까지 듣는다.
        _fadeAt = _calm.time + _random.Next(28, 41);
        if (_calm.clip.length - _fadeAt < FadeOut + 20f)
            _fadeAt = _calm.clip.length - FadeOut;
    }

    private void EndPassage(float duration)
    {
        _playingPassage = false;
        _wait = duration + _random.Next(25, 46);
        _calm.DOKill();
        FadeCalm(0f, duration).OnComplete(() =>
        {
            _resume = _calm.isPlaying && _calm.clip.length - _calm.time > FadeIn + FadeOut;
            if (_resume) _calm.Pause();
            else _calm.Stop();
        });
    }
}
