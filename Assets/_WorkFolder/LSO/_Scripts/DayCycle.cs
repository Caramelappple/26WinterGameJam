using System;
using CoreLib;
using UnityEngine;

//낮과 밤을 번갈아 돌리며 햇빛과 하늘빛을 바꾼다
public sealed class DayCycle : MonoSingleton<DayCycle>
{
    private static readonly int DarknessId = Shader.PropertyToID("_Darkness");

    [SerializeField] private DayCycleSO data;
    [SerializeField] private Light sun;

    private float _time;
    private float _darkness;
    private Color _daySun;
    private float _daySunIntensity;
    private Color _dayAmbient;
    private Color _dayFog;

    //밤이 되면 true, 낮이 되면 false
    public event Action<bool> OnNightChanged;

    public bool IsNight { get; private set; }
    public DayCycleSO Data => data;

    private void Update()
    {
        _time = Mathf.Repeat(_time + Time.deltaTime, data.DayLength + data.NightLength);

        bool isNight = _time >= data.DayLength;
        if (isNight != IsNight)
        {
            IsNight = isNight;
            OnNightChanged?.Invoke(isNight);
        }

        float target = IsNight ? 1f : 0f;
        if (Mathf.Approximately(_darkness, target)) return;

        if (_darkness <= 0f)
            ReadDay();

        _darkness = Mathf.MoveTowards(_darkness, target, Time.deltaTime / data.FadeTime);
        Paint();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Shader.SetGlobalFloat(DarknessId, 0f);
    }

    //씬이 다 켜진 뒤에야 이 씬의 하늘색을 읽을 수 있어 해가 지기 직전에 부른다
    private void ReadDay()
    {
        _daySun = sun.color;
        _daySunIntensity = sun.intensity;
        _dayAmbient = RenderSettings.ambientLight;
        _dayFog = RenderSettings.fogColor;
    }

    private void Paint()
    {
        //반쯤 어두울 때 노을이 가장 짙다
        float dusk = Mathf.Sin(_darkness * Mathf.PI) * data.DuskStrength;

        sun.color = Color.Lerp(Color.Lerp(_daySun, data.NightSun, _darkness), data.DuskSun, dusk);
        sun.intensity = Mathf.Lerp(_daySunIntensity, data.NightSunIntensity, _darkness);
        RenderSettings.ambientLight = Color.Lerp(_dayAmbient, data.NightAmbient, _darkness);
        RenderSettings.fogColor = Color.Lerp(Color.Lerp(_dayFog, data.NightFog, _darkness), data.DuskFog, dusk);
        Shader.SetGlobalFloat(DarknessId, _darkness);
    }
}
