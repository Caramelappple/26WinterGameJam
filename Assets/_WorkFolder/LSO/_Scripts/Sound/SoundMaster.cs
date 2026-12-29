using DevLib.SoundSystem.Runtime;
using UnityEngine;

// 게임 설정의 믹서 볼륨과 별도로, 제작 중에 조절하는 기본 음량이다.
public sealed class SoundMaster : ScriptableObject
{
    public SfxLibrary library;
    public SoundClipSO exploration;
    public SoundClipSO battle;

    [Range(0f, 1f)] public float master = 1f;
    [Range(0f, 1f)] public float music = 1f;
    [Range(0f, 1f)] public float ambience = 1f;
    [Range(0f, 1f)] public float effects = 1f;

    public float Gain(SoundClipSO sound)
    {
        if (sound.audioType == DevLib.SoundSystem.Runtime.AudioType.Music) return master * music;
        return master * (sound.isLoop ? ambience : effects);
    }

    public float Volume(SoundClipSO sound) => sound.Volume * Gain(sound);
}
