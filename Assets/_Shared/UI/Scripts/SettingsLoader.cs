using DevLib.SoundSystem;
using UnityEngine;
using UnityEngine.Audio;

namespace UI
{
    public sealed class SettingsLoader : MonoBehaviour
    {
        private const float DefaultVolume = 1f;

        [SerializeField] private AudioMixer mixer;

        private void Start()
        {
            Apply(VolumeType.MasterVolume);
            Apply(VolumeType.BgmVolume);
            Apply(VolumeType.SfxVolume);

            if (PlayerPrefs.HasKey(FullscreenToggle.Key))
                Screen.fullScreen = PlayerPrefs.GetInt(FullscreenToggle.Key) == 1;
        }

        private void Apply(VolumeType type)
        {
            float volume = PlayerPrefs.GetFloat(type.ToString(), DefaultVolume);
            mixer.SetFloat(type.ToString(), Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f);
        }
    }
}
