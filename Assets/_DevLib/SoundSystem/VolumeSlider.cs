using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace DevLib.SoundSystem
{
    public enum VolumeType
    {
        MasterVolume, BgmVolume, SfxVolume
    }

    [RequireComponent(typeof(Slider))]
    [DisallowMultipleComponent]
    public sealed class VolumeSlider : MonoBehaviour
    {
        private const float DefaultVolume = 1f;

        [Header("연결")]
        [SerializeField] private AudioMixer mixer;
        [Tooltip("enum 이름은 믹서에 노출한 파라미터 이름과 같아야 함")]
        [SerializeField] private VolumeType type;
        [SerializeField] private TMP_Text valueText;

        private Slider _slider;

        private string Parameter => type.ToString();

        private void Awake() => _slider = GetComponent<Slider>();

        private void OnEnable()
        {
            float saved = PlayerPrefs.GetFloat(Parameter, DefaultVolume);
            _slider.SetValueWithoutNotify(Mathf.Round(saved * _slider.maxValue));
            ShowValue();
            _slider.onValueChanged.AddListener(HandleValueChanged);
        }

        private void Start() => Apply(_slider.normalizedValue);

        private void OnDisable()
        {
            _slider.onValueChanged.RemoveListener(HandleValueChanged);
            PlayerPrefs.Save();
        }

        private void HandleValueChanged(float step)
        {
            Apply(_slider.normalizedValue);
            PlayerPrefs.SetFloat(Parameter, _slider.normalizedValue);
            ShowValue();
        }

        private void ShowValue() => valueText.text = $"{_slider.value}";

        private void Apply(float volume)
            => mixer.SetFloat(Parameter, Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f);
    }
}
