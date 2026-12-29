using System.Collections.Generic;
using DevLib.ServiceLocator;
using DevLib.SoundSystem.Runtime;
using UnityEngine;

public sealed class Sfx : MonoBehaviour
{
    // 라이브러리는 공유 데이터만 보관하고 재생 순서와 쿨타임은 실행 중에만 관리한다.
    private sealed class Playback
    {
        public SfxLibrary.Entry entry;
        public int index;
        public float nextTime;
        public bool looping;
    }

    [SerializeField] private SoundMaster master;

    private static Sfx _active;
    private readonly Dictionary<SfxId, Playback> _sounds = new();

    private void Awake()
    {
        if (_active && _active != this) return;
        _active = this;
        foreach (SfxLibrary.Entry entry in master.library.Entries)
            Register(entry);
    }

    private void OnDestroy()
    {
        if (_active == this) _active = null;
    }

    /// <summary>라이브러리 에셋을 변경하지 않고 이번 실행에 쓸 효과음을 등록한다.</summary>
    public static bool Register(SfxLibrary.Entry entry)
    {
        if (!_active || entry == null) return false;
        if (entry.clips == null || entry.clips.Length == 0 ||
            System.Array.Exists(entry.clips, clip => !clip || !clip.clip || (clip.isLoop && entry.clips.Length > 1)))
        {
            Debug.LogWarning($"SFX {entry.sound}: 클립이 없거나 반복음이 여러 클립과 섞여 있습니다.", _active.master.library);
            return false;
        }

        if (_active._sounds.TryAdd(entry.sound, new Playback { entry = entry })) return true;
        Debug.LogWarning($"SFX {entry.sound}: 이미 등록된 효과음입니다.", _active.master.library);
        return false;
    }

    // 0은 오디오 서비스의 일반 효과음 채널이다. 반복음은 ID마다 한 채널만 쓴다.
    private static int Channel(SfxId id) => (int)id + 1;

    public static void Play(SfxId id)
    {
        if (!_active || !AudioService.Active) return;
        if (!_active._sounds.TryGetValue(id, out Playback state))
        {
            Debug.LogWarning($"SFX {id}: 라이브러리에 등록되지 않았습니다.", _active.master.library);
            return;
        }

        if (state.looping || Time.unscaledTime < state.nextTime) return;
        SoundClipSO[] clips = state.entry.clips;
        SoundClipSO clip = clips[state.index];
        state.index = (state.index + 1) % clips.Length;
        state.nextTime = Time.unscaledTime + state.entry.interval;
        state.looping = clip.isLoop;
        Play(clip, clip.isLoop ? Channel(id) : 0);
    }

    public static void Play(SoundClipSO clip, int channel = 0)
    {
        if (AudioService.Active && clip)
            AudioService.Active.PlaySfx(clip, channel, _active ? _active.master.Gain(clip) : 1f);
    }

    public static void StopLoop(SfxId id)
    {
        if (!_active || !_active._sounds.TryGetValue(id, out Playback state) || !state.looping) return;
        if (AudioService.Active) AudioService.Active.StopSfx(Channel(id));
        state.looping = false;
        state.nextTime = 0f;
    }

    public static void StopAll()
    {
        if (!_active) return;
        if (AudioService.Active) AudioService.Active.StopAllSfx();
        foreach (Playback state in _active._sounds.Values)
        {
            state.looping = false;
            state.nextTime = 0f;
        }
    }
}
