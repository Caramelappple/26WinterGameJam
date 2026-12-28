using CoreLib;
using DevLib.SoundSystem.Runtime;
using DG.Tweening;
using UnityEngine;

namespace DevLib.SoundSystem
{
    public sealed class MusicPlayer : MonoSingleton<MusicPlayer>
    {
        [Header("연결")]
        [SerializeField] private SoundPlayer player;
        [SerializeField] private SoundClipSO music;

        [Header("페이드")]
        [SerializeField] private float fadeTime = 1f;

        private SoundClipSO _current;

        private AudioSource Source => player.GetComponent<AudioSource>();

        protected override void Awake()
        {
            base.Awake();
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (!_current) Play(music);
        }

        public void Play(SoundClipSO clip)
        {
            if (clip == _current && player.IsPlaying) return;

            _current = clip;
            Source.DOKill();
            Source.DOFade(0f, player.IsPlaying ? fadeTime : 0f)
                .SetUpdate(true)
                .OnComplete(() => FadeIn(clip));
        }

        public void Stop()
        {
            _current = null;
            Source.DOKill();
            Source.DOFade(0f, fadeTime)
                .SetUpdate(true)
                .OnComplete(player.ForceStopSound);
        }

        private void FadeIn(SoundClipSO clip)
        {
            player.PlaySound(clip);

            float volume = Source.volume;
            Source.volume = 0f;
            Source.DOFade(volume, fadeTime).SetUpdate(true);
        }
    }
}
