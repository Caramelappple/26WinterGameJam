using DevLib.EventChannel;
using DevLib.InputSO;
using DevLib.SoundSystem.Runtime;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

//새 게임을 시작하면 보여주는 인트로. 끝나거나 건너뛰면 게임 씬을 부른다
public sealed class IntroCutscene : MonoBehaviour
{
    //씬 로더의 페이드가 끝나기 전에 부른 씬은 버려져서 그동안은 건너뛰지 못한다
    private const float SkipDelay = 1f;

    [Header("씬")]
    [SerializeField] private StringEventChannelSO loadChannel;
    [SerializeField] private string gameScene;
    [SerializeField] private UIInputSO input;

    [Header("화면")]
    [SerializeField] private Transform view;
    [SerializeField] private CanvasGroup blackout;
    [SerializeField] private Volume blurVolume;
    [SerializeField] private IntroWave wave;

    [Header("카메라 위치")]
    [SerializeField] private Transform waterShot;

    [Header("갈매기")]
    [SerializeField] private SoundClipSO[] gulls;
    [SerializeField] private float gullInterval = 2.5f;

    [Header("시간")]
    [Tooltip("컷 1: 검은 화면에서 소리만 들리는 시간")]
    [SerializeField] private float soundOnlyTime = 2f;
    [Tooltip("컷 2: 검은 화면이 걷히는 시간")]
    [SerializeField] private float revealTime = 1.5f;
    [Tooltip("컷 2: 초점이 맞는 시간")]
    [SerializeField] private float focusTime = 2.5f;
    [Tooltip("컷 3: 파도가 오르내리는 시간")]
    [SerializeField] private float waveTime = 0.75f;
    [Tooltip("컷 3: 파도 사이로 병이 보이는 시간")]
    [SerializeField] private float glimpseTime = 2f;
    [Tooltip("컷 4: 흐려지며 어두워지는 시간")]
    [SerializeField] private float endTime = 2f;

    [Header("흐림")]
    [SerializeField] private float maxBlur = 30f;
    [SerializeField] private float glimpseBlur = 9f;

    private TiltShift _blur;
    private Sequence _sequence;
    private float _startedAt;
    private float _nextGull;
    private int _gullIndex;
    private bool _isDone;

    private void Awake()
    {
        //공유 에셋은 두고 복사본의 값을 바꾼다
        blurVolume.profile.TryGet(out _blur);
        _blur.radius.Override(maxBlur);
        blackout.alpha = 1f;
        view.SetPositionAndRotation(waterShot.position, waterShot.rotation);
    }

    private void OnEnable()
    {
        input.OnKeyHoldSkip += Skip;
    }

    private void OnDisable()
    {
        input.OnKeyHoldSkip -= Skip;
    }

    private void Start()
    {
        _startedAt = Time.unscaledTime;
        Sfx.Play(SfxId.Ocean);
        Play();
    }

    private void Update()
    {
        if (gulls.Length == 0 || Time.unscaledTime < _nextGull) return;

        Sfx.Play(gulls[_gullIndex]);
        _gullIndex = (_gullIndex + 1) % gulls.Length;
        _nextGull = Time.unscaledTime + gullInterval;
    }

    private void OnDestroy()
    {
        _sequence?.Kill();
        //갈매기처럼 긴 소리가 게임 씬까지 이어지지 않게 모두 끊는다
        Sfx.StopAll();
    }

    private void Play()
    {
        _sequence = DOTween.Sequence();
        _sequence.AppendInterval(soundOnlyTime);

        //컷 2: 수면 높이에서 본 흐린 바다가 드러난 뒤 초점이 맞는다
        _sequence.Append(blackout.DOFade(0f, revealTime));
        _sequence.Append(Blur(glimpseBlur, focusTime));

        //컷 3: 파도가 병을 한 번 가렸다가 지나간다
        _sequence.AppendInterval(glimpseTime * 0.5f);
        _sequence.Append(wave.Cover(0.75f, waveTime));
        _sequence.Append(wave.Cover(0f, waveTime));
        _sequence.AppendInterval(glimpseTime);

        //컷 4
        _sequence.Append(Blur(maxBlur, endTime));
        _sequence.Join(blackout.DOFade(1f, endTime).SetEase(Ease.InQuad));
        _sequence.OnComplete(Finish);
    }

    private Tween Blur(float radius, float time)
        => DOTween.To(() => _blur.radius.value, value => _blur.radius.value = value, radius, time);

    private void Skip()
    {
        if (Time.unscaledTime - _startedAt < SkipDelay) return;

        Finish();
    }

    private void Finish()
    {
        if (_isDone) return;

        _isDone = true;
        _sequence.Kill();
        loadChannel.Raise(gameScene);
    }
}
